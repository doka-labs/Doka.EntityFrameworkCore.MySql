namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class
    FunkyDataQueryMySqlFixture : FunkyDataQueryTestBase<FunkyDataQueryMySqlFixture>.FunkyDataQueryFixtureBase,
    ITestSqlLoggerFactory
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;
}
