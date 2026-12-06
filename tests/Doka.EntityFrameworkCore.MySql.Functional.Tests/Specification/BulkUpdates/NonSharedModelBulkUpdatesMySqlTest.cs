using Microsoft.EntityFrameworkCore.BulkUpdates;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.BulkUpdates;

/// <summary>
/// Executes non-shared-model bulk updates, including table splitting and
/// entity-splitting shapes.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class NonSharedModelBulkUpdatesMySqlTest
    : NonSharedModelBulkUpdatesRelationalTestBase
{
    public NonSharedModelBulkUpdatesMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;
}
