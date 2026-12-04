using OwnedNavigations = Microsoft.EntityFrameworkCore.Query.Associations.OwnedNavigations;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    OwnedNavigationsCollectionMySqlTest : OwnedNavigations.OwnedNavigationsCollectionRelationalTestBase<
    OwnedNavigationsMySqlFixture>
{
    public OwnedNavigationsCollectionMySqlTest(
        OwnedNavigationsMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
