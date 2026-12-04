namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class TemporalMigrationBenchmarkContext : DbContext
{
    public TemporalMigrationBenchmarkContext(
        DbContextOptions<TemporalMigrationBenchmarkContext> options
    ) : base(options) { }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<TemporalBenchmarkEntity>(entity =>
        {
            entity.ToTable(
                "TemporalBenchmarkEntities",
                table => table.IsTemporal(temporal => temporal.UseHistoryTable("TemporalBenchmarkEntityHistory")));

            entity
                .Property(property => property.Name)
                .HasMaxLength(128);
        });
    }
}
