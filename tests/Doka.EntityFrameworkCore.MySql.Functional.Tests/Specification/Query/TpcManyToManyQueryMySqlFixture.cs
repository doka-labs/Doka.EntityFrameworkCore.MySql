namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class TpcManyToManyQueryMySqlFixture : TPCManyToManyQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
