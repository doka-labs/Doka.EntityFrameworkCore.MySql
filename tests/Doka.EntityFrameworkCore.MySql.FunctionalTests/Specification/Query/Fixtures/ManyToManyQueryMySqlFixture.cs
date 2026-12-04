namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

public sealed class ManyToManyQueryMySqlFixture : ManyToManyQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
