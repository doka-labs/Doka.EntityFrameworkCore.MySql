using Navigations = Microsoft.EntityFrameworkCore.Query.Associations.Navigations;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    NavigationsPrimitiveCollectionMySqlTest : Navigations.NavigationsPrimitiveCollectionRelationalTestBase<
    NavigationsMySqlFixture>
{
    public NavigationsPrimitiveCollectionMySqlTest(
        NavigationsMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
