namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Infrastructure;

/// <summary>
/// Verifies that connection strings and connections can be switched between two databases.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TwoDatabasesMySqlTest : TwoDatabasesTestBase, IClassFixture<TwoDatabasesMySqlTest.MySqlFixture>
{
    private static readonly string s_dummyConnectionString = new MySqlConnectionStringBuilder
    {
        Server = "localhost",
        UserID = "root",
        Database = "DokaDummy",

        // Declaring the provider invariants here keeps the shared EF test
        // focused on interceptor-driven database switching.
        ApplicationName = MySqlDiagnostics.DefaultDriverPoolName,
        GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
    }.ConnectionString;

    public TwoDatabasesMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    private MySqlFixture TypedFixture => (MySqlFixture)Fixture;

    protected override string DummyConnectionString => s_dummyConnectionString;

    protected override DbContextOptionsBuilder CreateTestOptions(
        DbContextOptionsBuilder optionsBuilder,
        bool withConnectionString = false,
        bool withNullConnectionString = false
    )
    {
        if (!withConnectionString)
        {
            return optionsBuilder.UseMySql(
                s_dummyConnectionString,
                MySqlTestStore.ServerVersion);
        }

        return optionsBuilder.UseMySql(
            withNullConnectionString
                ? null!
                : DummyConnectionString,
            MySqlTestStore.ServerVersion);
    }

    protected override TwoDatabasesWithDataContext CreateBackingContext(
        string databaseName
    ) => new(TypedFixture.CreateOptions(MySqlTestStore.Create(databaseName)));

    public sealed class MySqlFixture : ServiceProviderFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
