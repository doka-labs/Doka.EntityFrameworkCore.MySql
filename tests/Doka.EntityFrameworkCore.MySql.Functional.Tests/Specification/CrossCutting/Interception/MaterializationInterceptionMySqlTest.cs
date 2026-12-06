namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Interception;

/// <summary>
/// Runs singleton-interceptor and materialization-interceptor contracts against JSON-owned data.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class MaterializationInterceptionMySqlTest : MaterializationInterceptionTestBase<
    MaterializationInterceptionMySqlTest.MySqlLibraryContext>
{
    public MaterializationInterceptionMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    protected override DbContextOptionsBuilder AddOptions(
        DbContextOptionsBuilder builder
    ) => base.AddOptions(
        builder.UseTransientInternalServiceProvider());

    public sealed class MySqlLibraryContext : LibraryContext
    {
        public MySqlLibraryContext(
            DbContextOptions options
        ) : base(options) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder
                .Entity<TestEntity30244>()
                .OwnsMany(e => e.Settings, owned => owned.ToJson());
        }
    }
}
