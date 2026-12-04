namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    TptFiltersInheritanceQueryMySqlTest : TPTFiltersInheritanceQueryTestBase<TptFiltersInheritanceQueryMySqlFixture>
{
    public TptFiltersInheritanceQueryMySqlTest(
        TptFiltersInheritanceQueryMySqlFixture fixture
    ) : base(fixture) { }
}
