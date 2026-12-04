namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    TpcGearsOfWarQueryMySqlTest : TPCGearsOfWarQueryRelationalTestBase<TpcGearsOfWarQueryMySqlFixture>
{
    public TpcGearsOfWarQueryMySqlTest(
        TpcGearsOfWarQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    /// <summary>
    /// Executes the upstream take-then-order contract without assigning a deterministic
    /// relative order to rows whose requested <c>Rank</c> values are equal.
    /// </summary>
    [Theory]
    [InheritedTheoryData]
    public override Task Take_without_orderby_followed_by_orderBy_is_pushed_down1(
        bool async
    ) => VerifyTakeThenOrderByRank(async, cancellationToken: CancellationToken.None);

    /// <summary>
    /// Executes the equivalent query-syntax contract without assigning a deterministic
    /// relative order to rows whose requested <c>Rank</c> values are equal.
    /// </summary>
    [Theory]
    [InheritedTheoryData]
    public override Task Take_without_orderby_followed_by_orderBy_is_pushed_down2(
        bool async
    ) => VerifyTakeThenOrderByRank(async, cancellationToken: CancellationToken.None);

    [Theory]
    [SpecEngineLimitationTheory("MYSQL-MARIADB-TEMPORAL-MICROSECOND-PRECISION", "mysql84", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Non_string_concat_uses_appropriate_type_mapping(
        bool async
    ) => base.Non_string_concat_uses_appropriate_type_mapping(async);

    /// <summary>
    /// Verifies the complete result set and the requested SQL ordering independently,
    /// because SQL does not define the order of rows whose <c>Rank</c> values are equal.
    /// </summary>
    /// <remarks>
    /// The upstream LINQ-to-Objects expectation uses a stable sort and therefore retains
    /// the earlier <c>FullName</c> order for equal ranks. The translated SQL correctly
    /// replaces that ordering with <c>ORDER BY Rank</c>. MySQL documents that equal sort
    /// keys may be returned in any order, while MariaDB documents that another ordering
    /// expression is required to order ties. Sources:
    /// <see href="https://dev.mysql.com/doc/refman/8.4/en/limit-optimization.html">
    /// MySQL LIMIT query optimization</see> and
    /// <see href="https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/order-by">
    /// MariaDB ORDER BY</see>.
    /// </remarks>
    /// <param name="cancellationToken">The token observed before invoking the upstream tokenless assertion.</param>
    /// <param name="async">Whether the scenario exercises asynchronous execution.</param>
    private async Task VerifyTakeThenOrderByRank(
        bool async,
        CancellationToken cancellationToken
    )
    {
        // WHY: The upstream EF assertion callback does not expose a cancellation token.
        cancellationToken.ThrowIfCancellationRequested();

        // Act
        // WHY: The upstream harness executes the query and compares its rows in one call.
        await AssertQuery(
            async,
            TakeThenOrderByRankQuery.Create,
            elementSorter: fullName => fullName);

        // Assert
        Assert.Contains("ORDER BY `u0`.`Rank`", Fixture.TestSqlLoggerFactory.Sql, StringComparison.Ordinal);
    }
}
