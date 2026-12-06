namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class QueryFilterFuncletizationMySqlFixture : QueryFilterFuncletizationRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
