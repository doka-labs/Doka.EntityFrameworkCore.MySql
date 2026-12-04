namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class TpcManyToManyQueryMySqlFixture : TPCManyToManyQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
