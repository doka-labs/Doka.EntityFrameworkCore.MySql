namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

internal sealed class OverlongIndexMigrationContext : DbContext
{
    /// <summary>
    /// Initializes the OverlongIndexMigrationContext fixture.
    /// </summary>
    public OverlongIndexMigrationContext(
        DbContextOptions<OverlongIndexMigrationContext> options
    ) : base(options) { }
}
