namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    TpcFiltersInheritanceQueryMySqlTest : TPCFiltersInheritanceQueryTestBase<TpcFiltersInheritanceQueryMySqlFixture>
{
    public TpcFiltersInheritanceQueryMySqlTest(
        TpcFiltersInheritanceQueryMySqlFixture fixture
    ) : base(fixture) { }
}
