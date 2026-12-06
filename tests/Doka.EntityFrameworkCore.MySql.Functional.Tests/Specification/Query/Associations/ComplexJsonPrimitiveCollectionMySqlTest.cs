using ComplexJson = Microsoft.EntityFrameworkCore.Query.Associations.ComplexJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    ComplexJsonPrimitiveCollectionMySqlTest : ComplexJson.ComplexJsonPrimitiveCollectionRelationalTestBase<
    ComplexJsonMySqlFixture>
{
    public ComplexJsonPrimitiveCollectionMySqlTest(
        ComplexJsonMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
