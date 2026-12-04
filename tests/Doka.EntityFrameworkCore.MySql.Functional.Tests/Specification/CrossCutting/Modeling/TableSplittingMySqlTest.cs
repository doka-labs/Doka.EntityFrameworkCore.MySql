using Microsoft.EntityFrameworkCore.TestModels.TransportationModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Modeling;

/// <summary>
/// Validates relational table splitting and shared-row update behavior.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TableSplittingMySqlTest : TableSplittingTestBase
{
    public TableSplittingMySqlTest(
        NonSharedFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder
            .Entity<Engine>()
            .ToTable("Vehicles")
            .Property(e => e.Computed)
            .HasComputedColumnSql("1");
    }
}
