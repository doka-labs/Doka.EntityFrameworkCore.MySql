namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class TimestampRepairMigrationContext : DbContext
{
    /// <summary>
    /// Initializes the TimestampRepairMigrationContext fixture.
    /// </summary>
    public TimestampRepairMigrationContext(
        DbContextOptions<TimestampRepairMigrationContext> options
    ) : base(options) { }
}
