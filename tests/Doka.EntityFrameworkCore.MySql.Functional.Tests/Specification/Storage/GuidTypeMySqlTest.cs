using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class GuidTypeMySqlTest : RelationalTypeTestBase<Guid, GuidTypeMySqlFixture>
{
    public GuidTypeMySqlTest(
        GuidTypeMySqlFixture fixture
    ) : base(fixture) { }
}
