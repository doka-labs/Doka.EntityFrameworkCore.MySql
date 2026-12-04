using OwnedNavigations = Microsoft.EntityFrameworkCore.Query.Associations.OwnedNavigations;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class OwnedNavigationsStructuralEqualityMySqlTest : OwnedNavigations.
    OwnedNavigationsStructuralEqualityRelationalTestBase<OwnedNavigationsMySqlFixture>
{
    public OwnedNavigationsStructuralEqualityMySqlTest(
        OwnedNavigationsMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
