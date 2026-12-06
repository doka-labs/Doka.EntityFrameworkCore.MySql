namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class Ef6GroupByMySqlFixture : Ef6GroupByTestBase<Ef6GroupByMySqlFixture>.Ef6GroupByFixtureBase,
    ITestSqlLoggerFactory
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;
}
