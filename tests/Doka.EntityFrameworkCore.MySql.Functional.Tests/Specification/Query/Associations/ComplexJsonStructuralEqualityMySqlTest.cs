using ComplexJson = Microsoft.EntityFrameworkCore.Query.Associations.ComplexJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    ComplexJsonStructuralEqualityMySqlTest : ComplexJson.ComplexJsonStructuralEqualityRelationalTestBase<
    ComplexJsonMySqlFixture>
{
    public ComplexJsonStructuralEqualityMySqlTest(
        ComplexJsonMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
