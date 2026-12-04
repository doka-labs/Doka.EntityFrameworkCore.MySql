namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

internal sealed class TimestampRepairMigrationContext : DbContext
{
    /// <summary>
    /// Initializes the TimestampRepairMigrationContext fixture.
    /// </summary>
    public TimestampRepairMigrationContext(
        DbContextOptions<TimestampRepairMigrationContext> options
    ) : base(options) { }
}
