namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.NonShared;

/// <summary>
/// Exercises ad-hoc many-to-many models whose shape is built independently per test.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class AdHocManyToManyQueryMySqlTest : AdHocManyToManyQueryRelationalTestBase
{
    public AdHocManyToManyQueryMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
