namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class TpcGearsOfWarQueryMySqlFixture : TPCGearsOfWarQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
