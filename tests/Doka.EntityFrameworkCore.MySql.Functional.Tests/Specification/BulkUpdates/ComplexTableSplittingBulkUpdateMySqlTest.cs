using Microsoft.EntityFrameworkCore.Query.Associations.ComplexTableSplitting;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Executes the official complex-property table-splitting bulk-update
/// contract.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ComplexTableSplittingBulkUpdateMySqlTest
    : ComplexTableSplittingBulkUpdateRelationalTestBase<
        ComplexTableSplittingBulkUpdateMySqlFixture>
{
    public ComplexTableSplittingBulkUpdateMySqlTest(
        ComplexTableSplittingBulkUpdateMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(
        fixture,
        testOutputHelper) { }
}
