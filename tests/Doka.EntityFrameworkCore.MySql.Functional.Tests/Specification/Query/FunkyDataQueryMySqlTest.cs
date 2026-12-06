namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class FunkyDataQueryMySqlTest : FunkyDataQueryTestBase<FunkyDataQueryMySqlFixture>
{
    public FunkyDataQueryMySqlTest(
        FunkyDataQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    protected override QueryAsserter CreateQueryAsserter(
        FunkyDataQueryMySqlFixture fixture
    ) => new RelationalQueryAsserter(fixture, RewriteExpectedQueryExpression, RewriteServerQueryExpression);
}
