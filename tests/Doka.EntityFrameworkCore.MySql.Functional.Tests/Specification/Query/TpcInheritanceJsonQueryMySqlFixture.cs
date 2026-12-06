namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class TpcInheritanceJsonQueryMySqlFixture
    : TPCInheritanceJsonQueryRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override bool UseGeneratedKeys => false;
}
