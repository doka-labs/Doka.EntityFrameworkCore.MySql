using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    CompositeKeysSplitQueryMySqlTest : CompositeKeysSplitQueryRelationalTestBase<CompositeKeysQueryMySqlFixture>
{
    public CompositeKeysSplitQueryMySqlTest(
        CompositeKeysQueryMySqlFixture fixture
    ) : base(fixture) { }
}
