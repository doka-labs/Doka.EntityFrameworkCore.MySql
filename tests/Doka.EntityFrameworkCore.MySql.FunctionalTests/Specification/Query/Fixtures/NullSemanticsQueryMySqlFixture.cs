namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

public sealed class NullSemanticsQueryMySqlFixture : NullSemanticsQueryFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
