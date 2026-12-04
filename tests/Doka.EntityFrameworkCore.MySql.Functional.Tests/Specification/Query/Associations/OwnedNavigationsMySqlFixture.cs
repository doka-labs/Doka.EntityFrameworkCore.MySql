using OwnedNavigations = Microsoft.EntityFrameworkCore.Query.Associations.OwnedNavigations;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

/// <summary>
/// Shares the separately stored owned-navigation model across its query contracts.
/// </summary>
public sealed class OwnedNavigationsMySqlFixture : OwnedNavigations.OwnedNavigationsRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
