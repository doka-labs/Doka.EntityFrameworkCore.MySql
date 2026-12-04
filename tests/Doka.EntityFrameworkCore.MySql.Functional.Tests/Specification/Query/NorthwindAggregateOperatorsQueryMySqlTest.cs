using Microsoft.EntityFrameworkCore.TestModels.Northwind;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Executes the official relational aggregate-operator contract on the provider.
/// </summary>
/// <remarks>
/// MySQL documents approximate floating-point values as implementation-dependent and
/// recommends tolerance-based comparisons. Source:
/// <see href="https://dev.mysql.com/doc/refman/8.4/en/problems-with-float.html">
/// Problems with Floating-Point Values</see>.
/// </remarks>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class NorthwindAggregateOperatorsQueryMySqlTest : NorthwindAggregateOperatorsQueryRelationalTestBase<
    NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    private const decimal DecimalAggregateTolerance = 0.000000000001m;
    private const decimal DecimalFromFloatAggregateTolerance = 0.00001m;
    private const float FloatAggregateTolerance = 0.0000001f;

    public NorthwindAggregateOperatorsQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture) { }

    // MariaDB cannot represent these correlated derived-table shapes because its
    // JOIN grammar has no LATERAL form. Discovery links the executable skips to
    // the primary-source-backed disposition ledger.

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Multiple_collection_navigation_with_FirstOrDefault_chained(
        bool async
    ) => base.Multiple_collection_navigation_with_FirstOrDefault_chained(async);

    /// <summary>
    /// Verifies the active EF Core translation boundary for parameterized
    /// collections of composite anonymous values.
    /// </summary>
    /// <remarks>
    /// EF Core issue 14672 tracks decomposition of anonymous and tuple values.
    /// Source:
    /// <see href="https://github.com/dotnet/efcore/issues/14672">dotnet/efcore#14672</see>.
    /// </remarks>
    public override Task Contains_with_local_anonymous_type_array_closure(
        bool async
    ) => AssertTranslationFailed(() => base.Contains_with_local_anonymous_type_array_closure(async));

    /// <summary>
    /// Verifies the active EF Core translation boundary for parameterized
    /// collections of composite tuple values.
    /// </summary>
    /// <remarks>
    /// EF Core issue 14672 tracks decomposition of anonymous and tuple values.
    /// Source:
    /// <see href="https://github.com/dotnet/efcore/issues/14672">dotnet/efcore#14672</see>.
    /// </remarks>
    public override Task Contains_with_local_tuple_array_closure(
        bool async
    ) => AssertTranslationFailed(() => base.Contains_with_local_tuple_array_closure(async));

    /// <summary>
    /// Compares the maximally precise engine result with the CLR aggregate using a
    /// sub-picounit tolerance for their different floating-point evaluation order.
    /// </summary>
    public override Task Average_over_nested_subquery(
        bool async
    ) => AssertAverage(
        async,
        ss => ss
            .Set<Customer>()
            .OrderBy(customer => customer.CustomerID)
            .Take(3),
        selector: customer =>
            (decimal)customer.Orders.Average(double (order) =>
                5 + order.OrderDetails.Average(int (detail) => detail.ProductID)),
        asserter: (expected,
            actual) => Assert.InRange(expected - actual, -DecimalAggregateTolerance, DecimalAggregateTolerance));

    /// <summary>
    /// Compares the maximally precise engine result with the CLR aggregate using a
    /// sub-picounit tolerance for their different floating-point evaluation order.
    /// </summary>
    public override Task Average_over_max_subquery(
        bool async
    ) => AssertAverage(
        async,
        ss => ss
            .Set<Customer>()
            .OrderBy(customer => customer.CustomerID)
            .Take(3),
        selector: customer =>
            (decimal)customer.Orders.Average(int (order) =>
                5 + order.OrderDetails.Max(int (detail) => detail.ProductID)),
        asserter: (expected,
            actual) => Assert.InRange(expected - actual, -DecimalAggregateTolerance, DecimalAggregateTolerance));

    /// <summary>
    /// Uses the engine vendor's recommended tolerance instead of exact equality for
    /// approximate FLOAT aggregation.
    /// </summary>
    public override Task Average_on_float_column(
        bool async
    ) => AssertAverage(
        async,
        ss => ss
            .Set<OrderDetail>()
            .Where(detail => detail.ProductID == 1),
        selector: detail => detail.Discount,
        asserter: AssertFloatAggregate);

    /// <summary>
    /// Uses the engine vendor's recommended tolerance instead of exact equality for
    /// approximate FLOAT aggregation inside a projection.
    /// </summary>
    public override Task Average_on_float_column_in_subquery(
        bool async
    ) => AssertQuery(
        async,
        ss => ss
            .Set<Order>()
            .Where(order => order.OrderID < 10300)
            .Select(order => new
            {
                order.OrderID,
                Sum = order.OrderDetails.Average(detail => detail.Discount),
            }),
        elementSorter: element => element.OrderID,
        elementAsserter: (expected,
            actual) =>
        {
            Assert.Equal(expected.OrderID, actual.OrderID);
            AssertFloatAggregate(expected.Sum, actual.Sum);
        });

    /// <summary>
    /// Uses the engine vendor's recommended tolerance instead of exact equality for
    /// nullable approximate FLOAT aggregation inside a projection.
    /// </summary>
    public override Task Average_on_float_column_in_subquery_with_cast(
        bool async
    ) => AssertQuery(
        async,
        ss => ss
            .Set<Order>()
            .Where(order => order.OrderID < 10300)
            .Select(order => new
            {
                order.OrderID,
                Sum = order.OrderDetails.Average(detail => (float?)detail.Discount),
            }),
        elementSorter: element => element.OrderID,
        elementAsserter: (expected,
            actual) =>
        {
            Assert.Equal(expected.OrderID, actual.OrderID);
            Assert.Equal(expected.Sum.HasValue, actual.Sum.HasValue);

            if (expected.Sum is { } expectedSum
                && actual.Sum is { } actualSum)
            {
                AssertFloatAggregate(expectedSum, actualSum);
            }
        });

    /// <summary>
    /// Uses the engine vendor's recommended tolerance when a binary FLOAT is
    /// converted to DECIMAL before aggregation.
    /// </summary>
    public override Task Type_casting_inside_sum(
        bool async
    ) => AssertSum(
        async,
        ss => ss.Set<OrderDetail>(),
        selector: detail => (decimal)detail.Discount,
        asserter: (expected,
            actual) => Assert.InRange(
            expected - actual,
            -DecimalFromFloatAggregateTolerance,
            DecimalFromFloatAggregateTolerance));

    private static void AssertFloatAggregate(
        float expected,
        float actual
    ) => Assert.InRange(expected - actual, -FloatAggregateTolerance, FloatAggregateTolerance);
}
