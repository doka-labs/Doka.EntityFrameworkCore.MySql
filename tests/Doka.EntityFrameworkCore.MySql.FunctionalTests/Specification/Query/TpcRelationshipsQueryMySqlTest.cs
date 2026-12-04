namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TpcRelationshipsQueryMySqlTest : TPCRelationshipsQueryTestBase<TpcRelationshipsQueryMySqlFixture>
{
    public TpcRelationshipsQueryMySqlTest(
        TpcRelationshipsQueryMySqlFixture fixture
    ) : base(fixture) { }
}
