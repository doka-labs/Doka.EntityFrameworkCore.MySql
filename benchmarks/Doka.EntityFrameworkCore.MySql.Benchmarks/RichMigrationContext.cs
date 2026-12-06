namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed class RichMigrationContext : DbContext
{
    public RichMigrationContext(
        DbContextOptions<RichMigrationContext> options
    ) : base(options) { }

    public DbSet<BasicBenchmarkEntity> BasicEntities => Set<BasicBenchmarkEntity>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<BasicBenchmarkEntity>(entity =>
        {
            entity
                .Property(property => property.Name)
                .HasMaxLength(128);

            entity
                .Property(property => property.Payload)
                .HasColumnType("json");
        });
    }
}
