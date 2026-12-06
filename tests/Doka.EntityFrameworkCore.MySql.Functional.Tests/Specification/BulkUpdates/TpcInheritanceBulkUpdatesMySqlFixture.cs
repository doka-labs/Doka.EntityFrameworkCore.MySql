namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// MySQL fixture for TPC bulk updates.
/// </summary>
public class TpcInheritanceBulkUpdatesMySqlFixture
    : TPCInheritanceBulkUpdatesFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override bool UseGeneratedKeys => false;
}
