using OwnedJson = Microsoft.EntityFrameworkCore.Query.Associations.OwnedJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

/// <summary>
/// Shares the JSON-owned association model across its official query contracts.
/// </summary>
public sealed class OwnedJsonMySqlFixture : OwnedJson.OwnedJsonRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
