namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

public sealed class PrimitiveCollectionsQueryMySqlFixture :
    PrimitiveCollectionsQueryTestBase<PrimitiveCollectionsQueryMySqlFixture>.PrimitiveCollectionsQueryFixtureBase,
    ITestSqlLoggerFactory
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;
}
