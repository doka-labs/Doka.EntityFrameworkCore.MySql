namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Modeling;

/// <summary>
/// Validates table-per-type inheritance when owned dependents share table rows.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TptTableSplittingMySqlTest : TPTTableSplittingTestBase
{
    private const string OneParentInapplicableReason =
        "[spec-not-applicable:EFCORE-TPT-DEPENDENT-ONE-PARENT-NOT-APPLICABLE] "
        + "EF Core's official SQL Server TPT suite identifies this scenario as invalid for TPT. "
        + "See SpecDispositions.json.";

    public TptTableSplittingMySqlTest(
        NonSharedFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;

    [Fact(Skip = OneParentInapplicableReason)]
    public override Task Can_insert_dependent_with_just_one_parent()
        => base.Can_insert_dependent_with_just_one_parent();
}
