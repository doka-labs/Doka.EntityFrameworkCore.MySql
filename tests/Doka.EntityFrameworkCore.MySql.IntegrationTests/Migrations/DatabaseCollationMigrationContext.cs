namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

internal sealed class DatabaseCollationMigrationContext : DbContext
{
    /// <summary>
    /// Initializes the DatabaseCollationMigrationContext fixture.
    /// </summary>
    public DatabaseCollationMigrationContext(
        DbContextOptions<DatabaseCollationMigrationContext> options
    ) : base(options) { }
}
