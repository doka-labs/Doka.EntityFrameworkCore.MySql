namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    QueryFilterFuncletizationMySqlTest : QueryFilterFuncletizationTestBase<QueryFilterFuncletizationMySqlFixture>
{
    public QueryFilterFuncletizationMySqlTest(
        QueryFilterFuncletizationMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }
}
