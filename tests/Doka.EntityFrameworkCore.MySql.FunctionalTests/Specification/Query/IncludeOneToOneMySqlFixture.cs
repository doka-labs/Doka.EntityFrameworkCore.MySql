namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class
    IncludeOneToOneMySqlFixture : IncludeOneToOneTestBase<IncludeOneToOneMySqlFixture>.OneToOneQueryFixtureBase,
    ITestSqlLoggerFactory
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;
}
