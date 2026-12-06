namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Tracking;

/// <summary>
/// Runs graph updates with snapshot change tracking and relational transaction sharing.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class GraphUpdatesMySqlTest : GraphUpdatesTestBase<GraphUpdatesMySqlTest.MySqlFixture>
{
    public GraphUpdatesMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    protected override void UseTransaction(
        DatabaseFacade facade,
        IDbContextTransaction transaction
    ) => facade.UseTransaction(transaction.GetDbTransaction());

    public sealed class MySqlFixture : GraphUpdatesFixtureBase
    {
        protected override string StoreName => "GraphUpdatesSnapshotTest";

        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder,
            DbContext context
        )
        {
            modelBuilder.HasChangeTrackingStrategy(ChangeTrackingStrategy.Snapshot);

            base.OnModelCreating(modelBuilder, context);

            modelBuilder.Entity<AccessState>(builder =>
            {
                builder
                    .Property(entity => entity.AccessStateId)
                    .ValueGeneratedNever();

                builder.HasData(new AccessState { AccessStateId = 1 });
            });

            modelBuilder.Entity<Cruiser>(builder =>
            {
                builder
                    .Property(entity => entity.IdUserState)
                    .HasDefaultValue(1);

                builder
                    .HasOne(entity => entity.UserState)
                    .WithMany(entity => entity.Users)
                    .HasForeignKey(entity => entity.IdUserState);
            });

            modelBuilder.Entity<AccessStateWithSentinel>(builder =>
            {
                builder
                    .Property(entity => entity.AccessStateWithSentinelId)
                    .ValueGeneratedNever();

                builder.HasData(new AccessStateWithSentinel { AccessStateWithSentinelId = 1 });
            });

            modelBuilder.Entity<CruiserWithSentinel>(builder =>
            {
                builder
                    .Property(entity => entity.IdUserState)
                    .HasDefaultValue(1)
                    .HasSentinel(667);

                builder
                    .HasOne(entity => entity.UserState)
                    .WithMany(entity => entity.Users)
                    .HasForeignKey(entity => entity.IdUserState);
            });

            modelBuilder
                .Entity<SomethingOfCategoryA>()
                .Property<int>("CategoryId")
                .HasDefaultValue(1);

            modelBuilder
                .Entity<SomethingOfCategoryB>()
                .Property(entity => entity.CategoryId)
                .HasDefaultValue(2);

            modelBuilder
                .Entity<CompositeKeyWith<int>>()
                .Property(entity => entity.PrimaryGroup)
                .HasDefaultValue(1)
                .HasSentinel(1);

            modelBuilder
                .Entity<CompositeKeyWith<bool>>()
                .Property(entity => entity.PrimaryGroup)
                .HasDefaultValue(true);

            modelBuilder
                .Entity<CompositeKeyWith<bool?>>()
                .Property(entity => entity.PrimaryGroup)
                .HasDefaultValue(true);

            modelBuilder
                .Entity<OwnerWithKeyedCollection>()
                .OwnsMany(entity => entity.OwnedCollectionPrivateKey, owned => owned.HasKey("PrivateKey"));

            modelBuilder.Entity<OwnerRoot>(builder =>
            {
                builder.OwnsMany(
                    entity => entity.OptionalChildren,
                    owned =>
                    {
                        owned.HasKey("Id");
                        owned
                            .OwnsMany(entity => entity.Children)
                            .HasKey("Id");
                    });

                builder.OwnsMany(
                    entity => entity.RequiredChildren,
                    owned =>
                    {
                        owned.HasKey("Id");
                        owned
                            .OwnsMany(entity => entity.Children)
                            .HasKey("Id");
                    });
            });
        }
    }
}
