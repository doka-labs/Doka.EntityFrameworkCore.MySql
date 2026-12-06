using ComplexTable = Microsoft.EntityFrameworkCore.Query.Associations.ComplexTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ComplexTableSplittingMiscellaneousMySqlTest : ComplexTable.
    ComplexTableSplittingMiscellaneousRelationalTestBase<ComplexTableSplittingMySqlFixture>
{
    public ComplexTableSplittingMiscellaneousMySqlTest(
        ComplexTableSplittingMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
