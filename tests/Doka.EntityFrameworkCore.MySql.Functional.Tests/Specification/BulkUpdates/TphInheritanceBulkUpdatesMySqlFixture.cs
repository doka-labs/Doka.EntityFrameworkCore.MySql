namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for TPH bulk updates.
/// </summary>
public sealed class TphInheritanceBulkUpdatesMySqlFixture
    : TPHInheritanceBulkUpdatesFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
