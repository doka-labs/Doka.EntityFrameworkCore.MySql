namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Executes the official relational function contract on the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class
    NorthwindFunctionsQueryMySqlTest : NorthwindFunctionsQueryRelationalTestBase<
    NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindFunctionsQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture) { }
}
