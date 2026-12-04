namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public class TphInheritanceQueryMySqlFixture : TPHInheritanceQueryFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
