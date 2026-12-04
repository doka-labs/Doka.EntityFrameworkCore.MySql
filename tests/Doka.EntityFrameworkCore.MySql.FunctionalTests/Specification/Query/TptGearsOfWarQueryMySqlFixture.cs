namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class TptGearsOfWarQueryMySqlFixture : TPTGearsOfWarQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
