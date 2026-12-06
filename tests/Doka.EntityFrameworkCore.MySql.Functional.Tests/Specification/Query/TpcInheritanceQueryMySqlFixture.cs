namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public class TpcInheritanceQueryMySqlFixture : TPCInheritanceQueryFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override bool UseGeneratedKeys => false;
}
