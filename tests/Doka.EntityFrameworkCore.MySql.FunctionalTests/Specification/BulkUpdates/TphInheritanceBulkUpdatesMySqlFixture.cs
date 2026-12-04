namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for TPH bulk updates.
/// </summary>
public sealed class TphInheritanceBulkUpdatesMySqlFixture
    : TPHInheritanceBulkUpdatesFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
