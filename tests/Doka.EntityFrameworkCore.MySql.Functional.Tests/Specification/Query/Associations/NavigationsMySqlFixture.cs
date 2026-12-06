using Navigations = Microsoft.EntityFrameworkCore.Query.Associations.Navigations;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

/// <summary>
/// Shares the navigation-association model across collection, include, projection,
/// set-operation, primitive-collection, and equality contracts.
/// </summary>
public sealed class NavigationsMySqlFixture : Navigations.NavigationsRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
