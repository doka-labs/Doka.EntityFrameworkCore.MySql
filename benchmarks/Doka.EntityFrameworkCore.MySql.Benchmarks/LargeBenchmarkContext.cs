namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class LargeBenchmarkContext : DbContext
{
    private readonly int _entityTypeCount;

    public LargeBenchmarkContext(
        DbContextOptions<LargeBenchmarkContext> options,
        int entityTypeCount
    ) : base(options)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(entityTypeCount);
        _entityTypeCount = entityTypeCount;
    }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        for (var index = 0; index < _entityTypeCount; index++)
        {
            var entityName = $"LargeBenchmarkEntity{index:D3}";
            modelBuilder.SharedTypeEntity<Dictionary<string, object>>(
                entityName,
                entity =>
                {
                    entity.ToTable(entityName);
                    entity.IndexerProperty<int>("Id");
                    entity
                        .IndexerProperty<string>("Name")
                        .HasMaxLength(128);

                    entity
                        .IndexerProperty<string>("Payload")
                        .HasColumnType("json");

                    entity.HasKey("Id");
                });
        }
    }
}
