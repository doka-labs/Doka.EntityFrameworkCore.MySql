namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Executes the official TPH inheritance bulk-update contract.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TphInheritanceBulkUpdatesMySqlTest
    : TPHInheritanceBulkUpdatesTestBase<
        TphInheritanceBulkUpdatesMySqlFixture>
{
    public TphInheritanceBulkUpdatesMySqlTest(
        TphInheritanceBulkUpdatesMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(
        fixture,
        testOutputHelper) { }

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
    /// Executes the grouped self-referencing delete where immediate foreign-key
    /// enforcement permits the statement's complete target set.
    /// </summary>
    [Theory]
    [SpecEngineLimitationTheory(
        "MYSQL-MARIADB-IMMEDIATE-SELF-FK-DELETE",
        "mysql84",
        "mariadb114")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Delete_GroupBy_Where_Select_First_3(
        bool async
    ) => base.Delete_GroupBy_Where_Select_First_3(async);

    /// <summary>
    /// Activates the upstream-skipped hierarchy update subquery.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Update_where_hierarchy_subquery(
        bool async
    ) => base.Update_where_hierarchy_subquery(async);
}
