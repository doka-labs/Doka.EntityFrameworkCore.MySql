using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Tracking;

/// <summary>
/// Executes EF Core's optimistic-concurrency contract with binary row versions.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class OptimisticConcurrencyMySqlTest : OptimisticConcurrencyRelationalTestBase<MySqlF1Fixture, byte[]>
{
    public OptimisticConcurrencyMySqlTest(
        MySqlF1Fixture fixture
    ) : base(fixture) { }

    protected override void UseTransaction(
        DatabaseFacade facade,
        IDbContextTransaction transaction
    ) => facade.UseTransaction(transaction.GetDbTransaction());
}
