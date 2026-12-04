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

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;

    protected override DbContextOptionsBuilder AddNonSharedOptions(
        DbContextOptionsBuilder builder
    ) => base
        .AddNonSharedOptions(
            builder.UseTransientInternalServiceProvider())
        .ConfigureWarnings(warnings =>
            warnings.Ignore(RelationalEventId.OwnedEntityMappedToJsonCollectionWarning));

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
