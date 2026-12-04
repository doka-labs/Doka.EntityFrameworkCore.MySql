using ComplexTable = Microsoft.EntityFrameworkCore.Query.Associations.ComplexTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Associations;

/// <summary>
/// Shares one table-split complex-property model across the official association contracts.
/// </summary>
public sealed class ComplexTableSplittingMySqlFixture : ComplexTable.ComplexTableSplittingRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
