namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for TPT bulk updates.
/// </summary>
public class TptInheritanceBulkUpdatesMySqlFixture
    : TPTInheritanceBulkUpdatesFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
