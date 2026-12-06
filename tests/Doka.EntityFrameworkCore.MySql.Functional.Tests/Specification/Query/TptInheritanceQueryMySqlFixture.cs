namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public class TptInheritanceQueryMySqlFixture : TPTInheritanceQueryFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
