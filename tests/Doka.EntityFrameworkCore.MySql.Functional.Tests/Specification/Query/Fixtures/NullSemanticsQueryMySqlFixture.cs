namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

public sealed class NullSemanticsQueryMySqlFixture : NullSemanticsQueryFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
