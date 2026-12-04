namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Executes the official TPT inheritance bulk-update contract.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TptInheritanceBulkUpdatesMySqlTest
    : TPTInheritanceBulkUpdatesTestBase<
        TptInheritanceBulkUpdatesMySqlFixture>
{
    public TptInheritanceBulkUpdatesMySqlTest(
        TptInheritanceBulkUpdatesMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(
        fixture,
        testOutputHelper) { }

    /// <summary>
    /// Activates both upstream-skipped hierarchy delete predicates.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Delete_where_using_hierarchy(
        bool async
    ) => base.Delete_where_using_hierarchy(async);

    /// <summary>
    /// Activates the upstream-skipped derived hierarchy delete predicate.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Delete_where_using_hierarchy_derived(
        bool async
    ) => base.Delete_where_using_hierarchy_derived(async);

    /// <summary>
    /// Activates the upstream-skipped grouped delete projection.
    /// </summary>
    [Theory]
    [SpecFrameworkLimitationTheory("EFCORE-28525-BULK-ENTITY-PROJECTION")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Delete_GroupBy_Where_Select_First(
        bool async
    ) => base.Delete_GroupBy_Where_Select_First(async);

    /// <summary>
    /// Activates the upstream-skipped grouped scalar delete predicate.
    /// </summary>
    [Theory]
    [SpecFrameworkLimitationTheory("EFCORE-26753-GROUPING-FIRST-PROPERTY")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Delete_GroupBy_Where_Select_First_2(
        bool async
    ) => base.Delete_GroupBy_Where_Select_First_2(async);

    /// <summary>
    /// Activates the upstream-skipped hierarchy update subquery.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Update_where_hierarchy_subquery(
        bool async
    ) => base.Update_where_hierarchy_subquery(async);

    protected override void ClearLog() => Fixture.TestSqlLoggerFactory.Clear();
}
