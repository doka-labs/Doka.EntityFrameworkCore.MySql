using Microsoft.EntityFrameworkCore.Query.Associations.OwnedJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for owned navigations stored as JSON.
/// </summary>
public sealed class OwnedJsonBulkUpdateMySqlFixture
    : OwnedJsonRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
