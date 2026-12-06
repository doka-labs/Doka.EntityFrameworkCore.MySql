namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class ConsumedOnlyMigrationContext : DbContext
{
    /// <summary>
    /// Initializes the ConsumedOnlyMigrationContext fixture.
    /// </summary>
    public ConsumedOnlyMigrationContext(
        DbContextOptions<ConsumedOnlyMigrationContext> options
    ) : base(options) { }
}
