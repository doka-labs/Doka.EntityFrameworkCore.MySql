using JoinOneSelfPayload = Microsoft.EntityFrameworkCore.TestModels.ManyToManyFieldsModel.JoinOneSelfPayload;
using JoinOneToThreePayloadFull =
    Microsoft.EntityFrameworkCore.TestModels.ManyToManyFieldsModel.JoinOneToThreePayloadFull;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Loading;

/// <summary>
/// Verifies explicit loading for field-backed many-to-many navigations.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    ManyToManyFieldsLoadMySqlTest : ManyToManyFieldsLoadTestBase<ManyToManyFieldsLoadMySqlTest.MySqlFixture>
{
    public ManyToManyFieldsLoadMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : ManyToManyFieldsLoadFixtureBase, ITestSqlLoggerFactory
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder,
            DbContext context
        )
        {
            base.OnModelCreating(modelBuilder, context);

            modelBuilder
                .Entity<JoinOneSelfPayload>()
                .Property(e => e.Payload)
                .HasDefaultValueSql("UTC_TIMESTAMP()");

            modelBuilder
                .SharedTypeEntity<Dictionary<string, object>>("JoinOneToThreePayloadFullShared")
                .IndexerProperty<string>("Payload")
                .HasDefaultValue("Generated");

            modelBuilder
                .Entity<JoinOneToThreePayloadFull>()
                .Property(e => e.Payload)
                .HasDefaultValue("Generated");
        }
    }
}
