namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TpcInheritanceQueryMySqlTest : TPCInheritanceQueryTestBase<TpcInheritanceQueryMySqlFixture>
{
    public TpcInheritanceQueryMySqlTest(
        TpcInheritanceQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }

    protected override void UseTransaction(
        DatabaseFacade facade,
        IDbContextTransaction transaction
    ) => facade.UseTransaction(transaction.GetDbTransaction());
}
