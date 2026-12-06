namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

public sealed class ManyToManyQueryMySqlFixture : ManyToManyQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
