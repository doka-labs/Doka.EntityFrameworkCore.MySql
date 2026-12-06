namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class TptInheritanceJsonQueryMySqlFixture
    : TPTInheritanceJsonQueryRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
