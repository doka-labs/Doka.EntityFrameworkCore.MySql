using OwnedNavigations = Microsoft.EntityFrameworkCore.Query.Associations.OwnedNavigations;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class OwnedNavigationsPrimitiveCollectionMySqlTest : OwnedNavigations.
    OwnedNavigationsPrimitiveCollectionRelationalTestBase<OwnedNavigationsMySqlFixture>
{
    public OwnedNavigationsPrimitiveCollectionMySqlTest(
        OwnedNavigationsMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
