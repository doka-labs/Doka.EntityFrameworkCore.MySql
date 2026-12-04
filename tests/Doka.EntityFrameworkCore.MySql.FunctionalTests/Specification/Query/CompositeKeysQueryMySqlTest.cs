using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class CompositeKeysQueryMySqlTest : CompositeKeysQueryRelationalTestBase<CompositeKeysQueryMySqlFixture>
{
    public CompositeKeysQueryMySqlTest(
        CompositeKeysQueryMySqlFixture fixture
    ) : base(fixture) { }
}
