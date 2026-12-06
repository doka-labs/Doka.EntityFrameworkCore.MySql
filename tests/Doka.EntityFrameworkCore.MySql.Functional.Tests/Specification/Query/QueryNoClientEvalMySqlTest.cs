namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Ensures unsupported client evaluation is rejected after provider translation.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    QueryNoClientEvalMySqlTest : QueryNoClientEvalTestBase<NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public QueryNoClientEvalMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture) { }
}
