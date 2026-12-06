using ComplexTable = Microsoft.EntityFrameworkCore.Query.Associations.ComplexTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ComplexTableSplittingPrimitiveCollectionMySqlTest : ComplexTable.
    ComplexTableSplittingPrimitiveCollectionRelationalTestBase<ComplexTableSplittingMySqlFixture>
{
    public ComplexTableSplittingPrimitiveCollectionMySqlTest(
        ComplexTableSplittingMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
