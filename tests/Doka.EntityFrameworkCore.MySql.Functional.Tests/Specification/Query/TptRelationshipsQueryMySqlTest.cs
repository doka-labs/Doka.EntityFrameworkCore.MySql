namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TptRelationshipsQueryMySqlTest : TPTRelationshipsQueryTestBase<TptRelationshipsQueryMySqlFixture>
{
    public TptRelationshipsQueryMySqlTest(
        TptRelationshipsQueryMySqlFixture fixture
    ) : base(fixture) { }
}
