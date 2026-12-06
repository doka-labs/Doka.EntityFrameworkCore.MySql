using Microsoft.EntityFrameworkCore.TestModels.Northwind;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Runs raw entity SQL composition and parameterization through MySqlConnector parameters.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class FromSqlQueryMySqlTest : FromSqlQueryTestBase<NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public FromSqlQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    protected override DbParameter CreateDbParameter(
        string name,
        object value
    ) => new MySqlParameter
    {
        ParameterName = name,
        Value = value,
    };

    public override Task Bad_data_error_handling_invalid_cast_key(
        bool async
    ) => AssertProductMaterializationError(
        async,
        """
        SELECT [ProductName] AS [ProductID],
               [ProductID] AS [ProductName],
               [SupplierID],
               [UnitPrice],
               [UnitsInStock],
               [Discontinued],
               [CategoryID],
               [QuantityPerUnit],
               [UnitsOnOrder],
               [ReorderLevel]
        FROM [Products]
        """,
        CoreStrings.ErrorMaterializingPropertyInvalidCast("Product", "ProductID", typeof(int), typeof(string)),
        cancellationToken: CancellationToken.None);

    public override Task Bad_data_error_handling_invalid_cast(
        bool async
    ) => AssertProductMaterializationError(
        async,
        """
        SELECT [ProductID],
               [SupplierID] AS [UnitPrice],
               [ProductName],
               [SupplierID],
               [UnitsInStock],
               [Discontinued],
               [CategoryID],
               [QuantityPerUnit],
               [UnitsOnOrder],
               [ReorderLevel]
        FROM [Products]
        """,
        CoreStrings.ErrorMaterializingPropertyInvalidCast("Product", "UnitPrice", typeof(decimal?), typeof(int)),
        cancellationToken: CancellationToken.None);

    public override Task Bad_data_error_handling_invalid_cast_no_tracking(
        bool async
    ) => AssertProductMaterializationError(
        async,
        """
        SELECT [ProductName] AS [ProductID],
               [ProductID] AS [ProductName],
               [SupplierID],
               [UnitPrice],
               [UnitsInStock],
               [Discontinued],
               [CategoryID],
               [QuantityPerUnit],
               [UnitsOnOrder],
               [ReorderLevel]
        FROM [Products]
        """,
        CoreStrings.ErrorMaterializingPropertyInvalidCast("Product", "ProductID", typeof(int), typeof(string)),
        cancellationToken: CancellationToken.None,
        noTracking: true);

    public override Task Bad_data_error_handling_null(
        bool async
    ) => AssertProductMaterializationError(
        async,
        """
        SELECT [ProductID],
               [ProductName],
               [SupplierID],
               [UnitPrice],
               [UnitsInStock],
               NULL AS [Discontinued],
               [CategoryID],
               [QuantityPerUnit],
               [UnitsOnOrder],
               [ReorderLevel]
        FROM [Products]
        """,
        RelationalStrings.ErrorMaterializingPropertyNullReference("Product", "Discontinued", typeof(bool)),
        cancellationToken: CancellationToken.None);

    public override Task Bad_data_error_handling_null_no_tracking(
        bool async
    ) => AssertProductMaterializationError(
        async,
        """
        SELECT [ProductID],
               [ProductName],
               [SupplierID],
               [UnitPrice],
               [UnitsInStock],
               NULL AS [Discontinued],
               [CategoryID],
               [QuantityPerUnit],
               [UnitsOnOrder],
               [ReorderLevel]
        FROM [Products]
        """,
        RelationalStrings.ErrorMaterializingPropertyNullReference("Product", "Discontinued", typeof(bool)),
        cancellationToken: CancellationToken.None,
        noTracking: true);

    /// <summary>
    /// Checks the expected materialization failure for the supplied product query.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="async">Whether the scenario exercises asynchronous execution.</param>
    /// <param name="sql">The SQL text used by the scenario.</param>
    /// <param name="expectedMessage">The expected materialization failure message.</param>
    /// <param name="noTracking">Whether the query disables change tracking.</param>
    private async Task AssertProductMaterializationError(
        bool async,
        string sql,
        string expectedMessage,
        CancellationToken cancellationToken,
        bool noTracking = false
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var context = CreateContext();
        var query = context
            .Set<Product>()
            .FromSqlRaw(NormalizeDelimitersInRawString(sql));

        if (noTracking)
        {
            query = query.AsNoTracking();
        }

        var exception = async
            ? await Assert.ThrowsAsync<InvalidOperationException>(() =>
                query.ToListAsync(cancellationToken: cancellationToken))
            : Assert.Throws<InvalidOperationException>(() => query.ToList());

        Assert.Equal(expectedMessage, exception.Message);
    }
}
