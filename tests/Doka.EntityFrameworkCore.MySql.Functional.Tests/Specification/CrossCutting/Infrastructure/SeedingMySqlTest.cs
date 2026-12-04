namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Infrastructure;

/// <summary>
/// Exercises model seeding without leaking seeded entities into the context state manager.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class SeedingMySqlTest : SeedingTestBase
{
    protected override TestStore TestStore => MySqlTestStore.Create("SeedingTest");

    protected override SeedingContext CreateContextWithEmptyDatabase(
        string testId
    ) => new MySqlSeedingContext(testId);

    internal static DbContextOptionsBuilder ConfigureTransientOptions(
        DbContextOptionsBuilder optionsBuilder,
        string connectionString,
        MySqlServerVersion serverVersion
    ) => optionsBuilder
        .UseTransientInternalServiceProvider()
        .UseMySql(connectionString, serverVersion);

    private sealed class MySqlSeedingContext : SeedingContext
    {
        public MySqlSeedingContext(
            string testId
        ) : base(testId) { }

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder
        )
        {
            var connectionString =
                new MySqlConnectionStringBuilder(MySqlTestEnvironment.ConnectionString)
                {
                    Database = $"Seeds{TestId}",
                }.ConnectionString;

            ConfigureTransientOptions(optionsBuilder, connectionString, MySqlTestStore.ServerVersion);
        }
    }
}
