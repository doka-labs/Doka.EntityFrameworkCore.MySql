using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class LongTypeMySqlTest : RelationalTypeTestBase<long, LongTypeMySqlFixture>
{
    public LongTypeMySqlTest(
        LongTypeMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
