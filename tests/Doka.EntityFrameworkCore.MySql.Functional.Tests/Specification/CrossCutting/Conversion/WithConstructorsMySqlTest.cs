namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Conversion;

/// <summary>
/// Verifies constructor binding and materialization for relational query results.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class WithConstructorsMySqlTest : WithConstructorsTestBase<WithConstructorsMySqlTest.MySqlFixture>
{
    public WithConstructorsMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    protected override void UseTransaction(
        DatabaseFacade facade,
        IDbContextTransaction transaction
    ) => facade.UseTransaction(transaction.GetDbTransaction());

    public sealed class MySqlFixture : WithConstructorsFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder,
            DbContext context
        )
        {
            base.OnModelCreating(modelBuilder, context);

            modelBuilder
                .Entity<BlogQuery>()
                .HasNoKey()
                .ToSqlQuery("SELECT * FROM `Blog`");
        }
    }
}
