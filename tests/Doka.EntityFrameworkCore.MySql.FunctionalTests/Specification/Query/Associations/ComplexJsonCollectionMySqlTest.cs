using ComplexJson = Microsoft.EntityFrameworkCore.Query.Associations.ComplexJson;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    ComplexJsonCollectionMySqlTest : ComplexJson.ComplexJsonCollectionRelationalTestBase<ComplexJsonMySqlFixture>
{
    public ComplexJsonCollectionMySqlTest(
        ComplexJsonMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
