namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Conversion;

/// <summary>
/// Validates converted primary and foreign keys through EF Core's identity map.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class KeysWithConvertersMySqlTest : KeysWithConvertersTestBase<KeysWithConvertersMySqlTest.MySqlFixture>
{
    public KeysWithConvertersMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : KeysWithConvertersFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public override DbContextOptionsBuilder AddOptions(
            DbContextOptionsBuilder builder
        ) => base
            .AddOptions(builder)
            .ConfigureWarnings(warnings => warnings.Log(CoreEventId.CollectionWithoutComparer));
    }
}
