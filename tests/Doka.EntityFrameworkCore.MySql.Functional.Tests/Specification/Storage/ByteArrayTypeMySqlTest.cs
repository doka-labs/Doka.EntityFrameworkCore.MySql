using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ByteArrayTypeMySqlTest : RelationalTypeTestBase<byte[], ByteArrayTypeMySqlFixture>
{
    public ByteArrayTypeMySqlTest(
        ByteArrayTypeMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
