namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Loading;

/// <summary>
/// Verifies primary-key lookup through the generic DbSet API.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class FindMySqlTest : FindTestBase<FindMySqlTest.MySqlFixture>
{
    public FindMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    protected override TestFinder Finder { get; } = new FindViaSetFinder();

    public sealed class MySqlFixture : FindFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
