namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class TpcInheritanceJsonQueryMySqlFixture
    : TPCInheritanceJsonQueryRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override bool UseGeneratedKeys => false;
}
