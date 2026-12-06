namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Verifies the relational warnings emitted by provider query compilation.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class WarningsMySqlTest : WarningsTestBase<NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public WarningsMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture) { }
}
