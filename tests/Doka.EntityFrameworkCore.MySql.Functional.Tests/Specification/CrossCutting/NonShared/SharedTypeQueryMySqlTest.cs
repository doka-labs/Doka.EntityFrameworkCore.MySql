namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.NonShared;

/// <summary>
/// Runs shared-type entity queries over independently constructed relational models.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class SharedTypeQueryMySqlTest : SharedTypeQueryRelationalTestBase
{
    public SharedTypeQueryMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;
}
