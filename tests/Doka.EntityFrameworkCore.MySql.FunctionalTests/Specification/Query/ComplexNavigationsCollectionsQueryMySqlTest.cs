using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    ComplexNavigationsCollectionsQueryMySqlTest : ComplexNavigationsCollectionsQueryRelationalTestBase<
    ComplexNavigationsMySqlFixture>
{
    public ComplexNavigationsCollectionsQueryMySqlTest(
        ComplexNavigationsMySqlFixture fixture
    ) : base(fixture) { }
}
