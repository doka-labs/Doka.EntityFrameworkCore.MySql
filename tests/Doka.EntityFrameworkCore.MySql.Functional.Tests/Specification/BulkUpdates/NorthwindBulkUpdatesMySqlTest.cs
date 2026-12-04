using Microsoft.EntityFrameworkCore.BulkUpdates;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Executes the official relational Northwind bulk-update contract through the
/// provider's real update and delete translation pipeline.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class NorthwindBulkUpdatesMySqlTest
    : NorthwindBulkUpdatesRelationalTestBase<
        NorthwindBulkUpdatesMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindBulkUpdatesMySqlTest(
        NorthwindBulkUpdatesMySqlFixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper
    ) : base(
        fixture,
        testOutputHelper) { }

    /// <summary>
    /// Verifies that lifting a simple correlated CROSS APPLY to an inner join
    /// preserves every duplicate produced by the right-hand rowset.
    /// </summary>
    [Fact]
    public async Task Apply_rewrite_preserves_cross_apply_multiplicity()
    {
        // Arrange
        var createContext = Fixture.GetContextCreator();
        await using var context =
            (NorthwindBulkUpdatesMySqlContext)createContext();

        var customerCount = await context.Customers
            .CountAsync(
                customer => EF.Functions.Like(
                    customer.CustomerID,
                    "F%"),
                TestContext.Current.CancellationToken);

        var orderCount = await context.Orders
            .CountAsync(
                order => order.OrderID > 5,
                TestContext.Current.CancellationToken);

        // Act
        var rows = await (
                from customer in context.Customers
                where EF.Functions.Like(customer.CustomerID, "F%")

                // WHY: This expression is built and evaluated inside the method, before the using scope of the
                // captured resource ends.
                // ReSharper disable once AccessToDisposedClosure
                from order in context.Orders.Where(order => order.OrderID > customer.CustomerID.Length)
                select new
                {
                    customer.CustomerID,
                    order.OrderID,
                })
            .ToListAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(customerCount * orderCount, rows.Count);
    }

    /// <summary>
    /// Verifies that lifting a simple correlated OUTER APPLY to a left join
    /// retains one null-extended row when its right-hand rowset is empty.
    /// </summary>
    [Fact]
    public async Task Apply_rewrite_preserves_outer_apply_null_extension()
    {
        // Arrange
        var createContext = Fixture.GetContextCreator();
        await using var context =
            (NorthwindBulkUpdatesMySqlContext)createContext();

        var expectedCount = await context.Customers
            .CountAsync(
                customer => EF.Functions.Like(
                    customer.CustomerID,
                    "F%"),
                TestContext.Current.CancellationToken);

        // Act
        var rows = await (
                from customer in context.Customers
                where EF.Functions.Like(customer.CustomerID, "F%")

                // WHY: This expression is built and evaluated inside the method, before the using scope of the
                // captured resource ends.
                // ReSharper disable once AccessToDisposedClosure
                from order in context
                    .Orders
                    .Where(order =>
                        order.OrderID < customer.CustomerID.Length)
                    .DefaultIfEmpty()
                select new
                {
                    customer.CustomerID,
                    OrderId = (int?)order!.OrderID,
                })
            .ToListAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectedCount, rows.Count);
        Assert.All(rows, row => Assert.Null(row.OrderId));
    }

    /// <summary>
    /// Activates the upstream-skipped grouped delete projection.
    /// </summary>
    [Theory]
    [SpecFrameworkLimitationTheory("EFCORE-28525-BULK-ENTITY-PROJECTION")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Delete_GroupBy_Where_Select(
        bool async
    ) => base.Delete_GroupBy_Where_Select(async);

    /// <summary>
    /// Activates the upstream-skipped grouped scalar delete predicate.
    /// </summary>
    [Theory]
    [SpecFrameworkLimitationTheory("EFCORE-26753-GROUPING-FIRST-PROPERTY")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Delete_GroupBy_Where_Select_2(
        bool async
    ) => base.Delete_GroupBy_Where_Select_2(async);

    /// <summary>
    /// Activates the upstream-skipped grouped scalar update predicate.
    /// </summary>
    [Theory]
    [SpecFrameworkLimitationTheory("EFCORE-26753-GROUPING-FIRST-PROPERTY")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Update_Where_GroupBy_First_set_constant_2(
        bool async
    ) => base.Update_Where_GroupBy_First_set_constant_2(async);
}
