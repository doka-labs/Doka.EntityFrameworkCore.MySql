namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class BoundaryIndexMigrationContext : DbContext
{
    /// <summary>
    /// Initializes the BoundaryIndexMigrationContext fixture.
    /// </summary>
    public BoundaryIndexMigrationContext(
        DbContextOptions<BoundaryIndexMigrationContext> options
    ) : base(options) { }
}
