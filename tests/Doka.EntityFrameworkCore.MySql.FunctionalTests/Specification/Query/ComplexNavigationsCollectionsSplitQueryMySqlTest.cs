using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    ComplexNavigationsCollectionsSplitQueryMySqlTest : ComplexNavigationsCollectionsSplitQueryRelationalTestBase<
    ComplexNavigationsMySqlFixture>
{
    public ComplexNavigationsCollectionsSplitQueryMySqlTest(
        ComplexNavigationsMySqlFixture fixture
    ) : base(fixture) { }
}
