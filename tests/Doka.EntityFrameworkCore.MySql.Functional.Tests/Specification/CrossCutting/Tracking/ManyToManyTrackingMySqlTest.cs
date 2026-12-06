using Microsoft.EntityFrameworkCore.TestModels.ManyToManyModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Tracking;

/// <summary>
/// Runs EF Core's many-to-many state-manager contract with MySQL-generated payload values.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    ManyToManyTrackingMySqlTest : ManyToManyTrackingRelationalTestBase<ManyToManyTrackingMySqlTest.MySqlFixture>
{
    public ManyToManyTrackingMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : ManyToManyTrackingRelationalFixture, ITestSqlLoggerFactory
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder,
            DbContext context
        )
        {
            base.OnModelCreating(modelBuilder, context);

            ConfigurePayloadDefaults<JoinOneSelfPayload>(modelBuilder);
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
