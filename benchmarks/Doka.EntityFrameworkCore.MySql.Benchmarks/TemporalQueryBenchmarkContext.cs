namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class TemporalQueryBenchmarkContext : DbContext
{
    public TemporalQueryBenchmarkContext(
        DbContextOptions<TemporalQueryBenchmarkContext> options
    ) : base(options) { }

    public DbSet<TemporalBenchmarkEntity> TemporalEntities => Set<TemporalBenchmarkEntity>();

    public DbSet<CteBenchmarkEntity> CteEntities => Set<CteBenchmarkEntity>();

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

        modelBuilder.Entity<CteBenchmarkEntity>(entity =>
        {
            entity.ToTable("CteBenchmarkEntities");
            entity
                .Property(property => property.Name)
                .HasMaxLength(128);
        });
    }
}
