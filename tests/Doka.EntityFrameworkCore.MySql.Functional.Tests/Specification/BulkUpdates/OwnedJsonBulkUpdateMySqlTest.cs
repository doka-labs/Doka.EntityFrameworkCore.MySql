using Microsoft.EntityFrameworkCore.Query.Associations.OwnedJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Executes the official owned-JSON bulk-update rejection and diagnostic
/// contract.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class OwnedJsonBulkUpdateMySqlTest
    : OwnedJsonBulkUpdateRelationalTestBase<
        OwnedJsonBulkUpdateMySqlFixture>
{
    public OwnedJsonBulkUpdateMySqlTest(
        OwnedJsonBulkUpdateMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(
        fixture,
        testOutputHelper) { }
}
