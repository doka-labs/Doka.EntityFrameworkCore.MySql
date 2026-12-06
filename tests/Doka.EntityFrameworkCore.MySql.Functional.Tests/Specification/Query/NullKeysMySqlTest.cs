namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class NullKeysMySqlTest : NullKeysTestBase<NullKeysMySqlFixture>
{
    public NullKeysMySqlTest(
        NullKeysMySqlFixture fixture
    ) : base(fixture) { }
}
