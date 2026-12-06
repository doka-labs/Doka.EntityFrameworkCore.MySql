namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed class SpatialMigrationContext : DbContext
{
    public SpatialMigrationContext(
        DbContextOptions<SpatialMigrationContext> options
    ) : base(options) { }

    public DbSet<BasicBenchmarkEntity> BasicEntities => Set<BasicBenchmarkEntity>();

    public DbSet<SpatialBenchmarkEntity> SpatialEntities => Set<SpatialBenchmarkEntity>();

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

        modelBuilder.Entity<SpatialBenchmarkEntity>(entity =>
        {
            entity
                .Property(property => property.Location)
                .HasColumnType("point")
                .HasSrid(4326);
        });
    }
}
