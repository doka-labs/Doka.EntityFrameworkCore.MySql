namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

public sealed class OptionalDependentQueryMySqlFixture : OptionalDependentQueryFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
