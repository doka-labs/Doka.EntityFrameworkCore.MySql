namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    TphFiltersInheritanceQueryMySqlTest : FiltersInheritanceQueryTestBase<TphFiltersInheritanceQueryMySqlFixture>
{
    public TphFiltersInheritanceQueryMySqlTest(
        TphFiltersInheritanceQueryMySqlFixture fixture
    ) : base(fixture) { }
}
