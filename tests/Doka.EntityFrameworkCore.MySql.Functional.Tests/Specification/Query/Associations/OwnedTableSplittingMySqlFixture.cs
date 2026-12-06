using OwnedTable = Microsoft.EntityFrameworkCore.Query.Associations.OwnedTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

/// <summary>
/// Shares the table-split owned-navigation model across its query contracts.
/// </summary>
public sealed class OwnedTableSplittingMySqlFixture : OwnedTable.OwnedTableSplittingRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
