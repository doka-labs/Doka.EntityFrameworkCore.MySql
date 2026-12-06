namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Interception;

/// <summary>
/// Exercises query-expression interceptors without diagnostic-listener subscriptions.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class QueryExpressionInterceptionMySqlTest : QueryExpressionInterceptionMySqlTestBase,
    IClassFixture<QueryExpressionInterceptionMySqlTest.MySqlFixture>
{
    public QueryExpressionInterceptionMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : InterceptionMySqlFixtureBase
    {
        protected override string StoreName => "QueryExpressionInterception";

        protected override bool ShouldSubscribeToDiagnosticListener => false;
    }
}
