namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Loading;

/// <summary>
/// Executes explicit navigation loading for reference and collection relationships.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class LoadMySqlTest : LoadTestBase<LoadMySqlTest.MySqlFixture>
{
    public LoadMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : LoadFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
