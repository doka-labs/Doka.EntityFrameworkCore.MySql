namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Interception;

/// <summary>
/// Exercises query-expression interceptors with diagnostic-listener subscriptions.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class QueryExpressionInterceptionWithDiagnosticsMySqlTest : QueryExpressionInterceptionMySqlTestBase,
    IClassFixture<QueryExpressionInterceptionWithDiagnosticsMySqlTest.MySqlFixture>
{
    public QueryExpressionInterceptionWithDiagnosticsMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : InterceptionMySqlFixtureBase
    {
        protected override string StoreName => "QueryExpressionInterceptionWithDiagnostics";

        protected override bool ShouldSubscribeToDiagnosticListener => true;
    }
}
