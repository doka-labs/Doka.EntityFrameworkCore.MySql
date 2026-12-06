namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Applications;

/// <summary>
/// Exercises relationship fixup for a large notification-based object graph.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class MonsterFixupMySqlTest : MonsterFixupTestBase<MonsterFixupMySqlTest.MySqlFixture>
{
    public MonsterFixupMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : MonsterFixupChangedOnlyFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override void OnModelCreating<TMessage, TProduct, TProductPhoto, TProductReview, TComputerDetail,
            TDimensions>(
            ModelBuilder builder
        )
        {
            base.OnModelCreating<TMessage, TProduct, TProductPhoto, TProductReview, TComputerDetail, TDimensions>(
                builder);

            builder
                .Entity<TMessage>()
                .HasKey(e => e.MessageId);

            builder
                .Entity<TProductPhoto>()
                .HasKey(e => e.PhotoId);

            builder
                .Entity<TProductReview>()
                .HasKey(e => e.ReviewId);
        }
    }
}
