namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class QueryFilterFuncletizationMySqlFixture : QueryFilterFuncletizationRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
