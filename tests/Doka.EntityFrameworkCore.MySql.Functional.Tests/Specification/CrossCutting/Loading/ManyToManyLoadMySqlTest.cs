using Microsoft.EntityFrameworkCore.TestModels.ManyToManyModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Loading;

/// <summary>
/// Verifies explicit loading for conventional and unidirectional many-to-many navigations.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ManyToManyLoadMySqlTest : ManyToManyLoadTestBase<ManyToManyLoadMySqlTest.MySqlFixture>
{
    public ManyToManyLoadMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : ManyToManyLoadFixtureBase, ITestSqlLoggerFactory
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder,
            DbContext context
        )
        {
            base.OnModelCreating(modelBuilder, context);

            ConfigurePayloadDefaults<JoinOneSelfPayload>(
                modelBuilder);

            ConfigurePayloadDefaults<UnidirectionalJoinOneSelfPayload>(modelBuilder);

            modelBuilder
                .SharedTypeEntity<Dictionary<string, object>>("JoinOneToThreePayloadFullShared")
                .IndexerProperty<string>("Payload")
                .HasDefaultValue("Generated");

            modelBuilder
                .SharedTypeEntity<Dictionary<string, object>>("UnidirectionalJoinOneToThreePayloadFullShared")
                .IndexerProperty<string>("Payload")
                .HasDefaultValue("Generated");

            modelBuilder
                .Entity<JoinOneToThreePayloadFull>()
                .Property(e => e.Payload)
                .HasDefaultValue("Generated");

            modelBuilder
                .Entity<UnidirectionalJoinOneToThreePayloadFull>()
                .Property(e => e.Payload)
                .HasDefaultValue("Generated");
        }

        private static void ConfigurePayloadDefaults<TEntity>(
            ModelBuilder modelBuilder
        )
            where TEntity : class
        {
            modelBuilder
                .Entity<TEntity>()
                .Property<DateTime>("Payload")
                .HasDefaultValueSql("UTC_TIMESTAMP()");
        }
    }
}
