using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class ComplexNavigationsCollectionsSplitSharedTypeQueryMySqlTest :
    ComplexNavigationsCollectionsSplitSharedTypeQueryRelationalTestBase<ComplexNavigationsSharedTypeMySqlFixture>
{
    public ComplexNavigationsCollectionsSplitSharedTypeQueryMySqlTest(
        ComplexNavigationsSharedTypeMySqlFixture fixture
    ) : base(fixture) { }
}
