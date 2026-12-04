using ComplexTable = Microsoft.EntityFrameworkCore.Query.Associations.ComplexTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ComplexTableSplittingStructuralEqualityMySqlTest : ComplexTable.
    ComplexTableSplittingStructuralEqualityRelationalTestBase<ComplexTableSplittingMySqlFixture>
{
    public ComplexTableSplittingStructuralEqualityMySqlTest(
        ComplexTableSplittingMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
