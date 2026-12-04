using ComplexTable = Microsoft.EntityFrameworkCore.Query.Associations.ComplexTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class ComplexTableSplittingProjectionMySqlTest : ComplexTable.
    ComplexTableSplittingProjectionRelationalTestBase<ComplexTableSplittingMySqlFixture>
{
    public ComplexTableSplittingProjectionMySqlTest(
        ComplexTableSplittingMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
