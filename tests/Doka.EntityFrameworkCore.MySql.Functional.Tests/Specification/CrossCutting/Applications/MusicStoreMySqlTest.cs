namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Applications;

/// <summary>
/// Runs the Music Store application model and data-access scenario against MySQL.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class MusicStoreMySqlTest : MusicStoreTestBase<MusicStoreMySqlTest.MySqlFixture>
{
    public MusicStoreMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : MusicStoreFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
