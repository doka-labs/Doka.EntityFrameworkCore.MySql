namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    TphFiltersInheritanceQueryMySqlTest : FiltersInheritanceQueryTestBase<TphFiltersInheritanceQueryMySqlFixture>
{
    public TphFiltersInheritanceQueryMySqlTest(
        TphFiltersInheritanceQueryMySqlFixture fixture
    ) : base(fixture) { }
}
