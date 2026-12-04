namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TptRelationshipsQueryMySqlTest : TPTRelationshipsQueryTestBase<TptRelationshipsQueryMySqlFixture>
{
    public TptRelationshipsQueryMySqlTest(
        TptRelationshipsQueryMySqlFixture fixture
    ) : base(fixture) { }
}
