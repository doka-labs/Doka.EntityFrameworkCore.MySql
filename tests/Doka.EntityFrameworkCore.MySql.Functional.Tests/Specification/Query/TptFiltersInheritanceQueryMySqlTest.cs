namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class
    TptFiltersInheritanceQueryMySqlTest : TPTFiltersInheritanceQueryTestBase<TptFiltersInheritanceQueryMySqlFixture>
{
    public TptFiltersInheritanceQueryMySqlTest(
        TptFiltersInheritanceQueryMySqlFixture fixture
    ) : base(fixture) { }
}
