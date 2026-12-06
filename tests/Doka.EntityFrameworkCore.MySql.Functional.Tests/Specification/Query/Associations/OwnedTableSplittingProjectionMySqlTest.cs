using OwnedTable = Microsoft.EntityFrameworkCore.Query.Associations.OwnedTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    OwnedTableSplittingProjectionMySqlTest : OwnedTable.OwnedTableSplittingProjectionRelationalTestBase<
    OwnedTableSplittingMySqlFixture>
{
    public OwnedTableSplittingProjectionMySqlTest(
        OwnedTableSplittingMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
