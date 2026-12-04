namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Applications;

/// <summary>
/// Guards against provider service initialization changing unrelated EF Core behavior.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    OverzealousInitializationMySqlTest : OverzealousInitializationTestBase<
    OverzealousInitializationMySqlTest.MySqlFixture>
{
    public OverzealousInitializationMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : OverzealousInitializationFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
