namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

public sealed class GearsOfWarQueryMySqlFixture : GearsOfWarQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
