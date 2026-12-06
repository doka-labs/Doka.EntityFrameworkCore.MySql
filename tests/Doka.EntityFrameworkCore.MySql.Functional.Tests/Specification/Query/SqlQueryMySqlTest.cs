namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Runs scalar and unmapped-type SQL composition through MySqlConnector parameters.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class SqlQueryMySqlTest : SqlQueryTestBase<NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public SqlQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    protected override DbParameter CreateDbParameter(
        string name,
        object value
    ) => new MySqlParameter
    {
        ParameterName = name,
        Value = value,
    };
}
