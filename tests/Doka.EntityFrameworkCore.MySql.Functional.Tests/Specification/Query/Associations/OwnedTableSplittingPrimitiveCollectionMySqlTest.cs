using OwnedTable = Microsoft.EntityFrameworkCore.Query.Associations.OwnedTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class OwnedTableSplittingPrimitiveCollectionMySqlTest : OwnedTable.
    OwnedTableSplittingPrimitiveCollectionRelationalTestBase<OwnedTableSplittingMySqlFixture>
{
    public OwnedTableSplittingPrimitiveCollectionMySqlTest(
        OwnedTableSplittingMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
