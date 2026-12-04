namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public class TphInheritanceQueryMySqlFixture : TPHInheritanceQueryFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
