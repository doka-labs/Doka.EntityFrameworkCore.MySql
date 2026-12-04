namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed class BenchmarkContext : DbContext
{
    public BenchmarkContext(
        DbContextOptions<BenchmarkContext> options
    ) : base(options) { }

    public DbSet<BasicBenchmarkEntity> BasicEntities => Set<BasicBenchmarkEntity>();

    public DbSet<TranslationBenchmarkEntity> TranslationEntities => Set<TranslationBenchmarkEntity>();

    public DbSet<SaveChangeBenchmarkEntity> SaveChangeEntities => Set<SaveChangeBenchmarkEntity>();

    public DbSet<SpatialBenchmarkEntity> SpatialEntities => Set<SpatialBenchmarkEntity>();

    /// <summary>
    /// Gets the indexed corpus used by parameterized-collection benchmarks.
    /// </summary>
    public DbSet<ParameterizedCollectionBenchmarkEntity> ParameterizedCollectionEntities
        => Set<ParameterizedCollectionBenchmarkEntity>();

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

        modelBuilder.Entity<TranslationBenchmarkEntity>(entity =>
        {
            entity
                .Property(property => property.Name)
                .HasMaxLength(128);

            entity
                .Property(property => property.BinaryPayload)
                .HasMaxLength(256);
        });

        modelBuilder.Entity<SpatialBenchmarkEntity>(entity =>
        {
            entity
                .Property(property => property.Location)
                .HasColumnType("point")
                .HasSrid(4326);
        });

        modelBuilder.Entity<ParameterizedCollectionBenchmarkEntity>(entity =>
        {
            entity
                .Property(property => property.BinaryId)
                .HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

            entity
                .Property(property => property.CharId)
                .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

            entity
                .HasIndex(property => property.BinaryId)
                .IsUnique();

            entity
                .HasIndex(property => property.CharId)
                .IsUnique();
        });
    }
}
