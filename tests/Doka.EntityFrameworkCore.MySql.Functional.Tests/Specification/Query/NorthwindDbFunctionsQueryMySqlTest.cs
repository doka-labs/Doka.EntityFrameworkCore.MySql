namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Executes the official relational database-function contract on the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class NorthwindDbFunctionsQueryMySqlTest : NorthwindDbFunctionsQueryRelationalTestBase<
    NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindDbFunctionsQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture) { }

    protected override string CaseSensitiveCollation => "utf8mb4_bin";

    protected override string CaseInsensitiveCollation => "utf8mb4_unicode_ci";
}
