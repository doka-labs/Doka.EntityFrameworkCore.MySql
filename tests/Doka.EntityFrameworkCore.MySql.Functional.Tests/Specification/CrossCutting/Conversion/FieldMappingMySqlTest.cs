namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Conversion;

/// <summary>
/// Executes field-backed model materialization with the provider's relational transaction.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class FieldMappingMySqlTest : FieldMappingTestBase<FieldMappingMySqlTest.MySqlFixture>
{
    public FieldMappingMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    protected override void UseTransaction(
        DatabaseFacade facade,
        IDbContextTransaction transaction
    ) => facade.UseTransaction(transaction.GetDbTransaction());

    public sealed class MySqlFixture : FieldMappingFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
