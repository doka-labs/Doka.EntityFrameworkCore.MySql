using Microsoft.EntityFrameworkCore.Query.Associations.ComplexJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Executes the official complex-property JSON bulk-update contract.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ComplexJsonBulkUpdateMySqlTest
    : ComplexJsonBulkUpdateRelationalTestBase<
        ComplexJsonBulkUpdateMySqlFixture>
{
    public ComplexJsonBulkUpdateMySqlTest(
        ComplexJsonBulkUpdateMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(
        fixture,
        testOutputHelper) { }
}
