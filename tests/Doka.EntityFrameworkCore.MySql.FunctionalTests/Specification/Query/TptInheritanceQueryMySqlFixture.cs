namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public class TptInheritanceQueryMySqlFixture : TPTInheritanceQueryFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
