using OwnedJson = Microsoft.EntityFrameworkCore.Query.Associations.OwnedJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    OwnedJsonPrimitiveCollectionMySqlTest : OwnedJson.OwnedJsonPrimitiveCollectionRelationalTestBase<
    OwnedJsonMySqlFixture>
{
    public OwnedJsonPrimitiveCollectionMySqlTest(
        OwnedJsonMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
