namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Concurrency;

/// <summary>
/// Verifies the default concurrency-detector behavior through the relational provider stack.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ConcurrencyDetectorEnabledMySqlTest : ConcurrencyDetectorEnabledRelationalTestBase<
    ConcurrencyDetectorEnabledMySqlTest.MySqlFixture>
{
    public ConcurrencyDetectorEnabledMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : ConcurrencyDetectorFixtureBase, ITestSqlLoggerFactory
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public TestSqlLoggerFactory TestSqlLoggerFactory => (TestSqlLoggerFactory)ListLoggerFactory;
    }
}
