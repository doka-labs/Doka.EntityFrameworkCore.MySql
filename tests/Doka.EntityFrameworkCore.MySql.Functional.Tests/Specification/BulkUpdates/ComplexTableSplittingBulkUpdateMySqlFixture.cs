using Microsoft.EntityFrameworkCore.Query.Associations.ComplexTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for complex-property table splitting.
/// </summary>
public sealed class ComplexTableSplittingBulkUpdateMySqlFixture
    : ComplexTableSplittingRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
