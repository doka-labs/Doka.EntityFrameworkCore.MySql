namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class IncompleteDatabaseCollationMigrationContext : DbContext
{
    /// <summary>
    /// Initializes the IncompleteDatabaseCollationMigrationContext fixture.
    /// </summary>
    public IncompleteDatabaseCollationMigrationContext(
        DbContextOptions<IncompleteDatabaseCollationMigrationContext> options
    ) : base(options) { }
}
