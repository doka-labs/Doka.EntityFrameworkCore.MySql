namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed class EmptyMigrationContext : DbContext
{
    public EmptyMigrationContext(
        DbContextOptions<EmptyMigrationContext> options
    ) : base(options) { }
}
