namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class NullKeysMySqlTest : NullKeysTestBase<NullKeysMySqlFixture>
{
    public NullKeysMySqlTest(
        NullKeysMySqlFixture fixture
    ) : base(fixture) { }
}
