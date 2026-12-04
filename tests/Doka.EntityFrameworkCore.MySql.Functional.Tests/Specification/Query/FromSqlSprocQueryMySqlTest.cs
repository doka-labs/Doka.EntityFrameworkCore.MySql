namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Verifies raw stored-procedure query execution through MySQL's CALL syntax.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    FromSqlSprocQueryMySqlTest : FromSqlSprocQueryTestBase<NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public FromSqlSprocQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture)
    {
        fixture.TestSqlLoggerFactory.Clear();
    }

    protected override string TenMostExpensiveProductsSproc => "CALL `Ten Most Expensive Products`();";

    protected override string CustomerOrderHistorySproc => "CALL `CustOrderHist`({0});";
}
