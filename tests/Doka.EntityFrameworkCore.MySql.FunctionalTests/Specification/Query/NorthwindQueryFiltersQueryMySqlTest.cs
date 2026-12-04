namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

/// <summary>
/// Executes the official Northwind query-filter contract with its dedicated model customizer.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class NorthwindQueryFiltersQueryMySqlTest : NorthwindQueryFiltersQueryTestBase<
    NorthwindQueryMySqlFixture<NorthwindQueryFiltersCustomizer>>
{
    public NorthwindQueryFiltersQueryMySqlTest(
        NorthwindQueryMySqlFixture<NorthwindQueryFiltersCustomizer> fixture
    ) : base(fixture) { }
}
