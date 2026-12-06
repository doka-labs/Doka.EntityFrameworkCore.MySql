namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class SourceIndexPrefixIntegrationContext : DbContext
{
    /// <summary>
    /// Initializes the SourceIndexPrefixIntegrationContext fixture.
    /// </summary>
    public SourceIndexPrefixIntegrationContext(
        DbContextOptions<SourceIndexPrefixIntegrationContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    ) => ConfigureIndex(modelBuilder, 24);

    internal static void ConfigureIndex(
        ModelBuilder modelBuilder,
        int prefixLength
    )
    {
        modelBuilder.Entity<IndexPrefixIntegrationRecord>(entity =>
        {
            entity.ToTable(IndexKeyMigrationContract.EvolutionTable);
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.Code)
                .HasMaxLength(96);

            entity
                .HasIndex(record => new
                {
                    record.TenantId,
                    record.Code,
                })
                .HasDatabaseName(IndexKeyMigrationContract.EvolutionIndex)
                .HasPrefixLength(0, prefixLength);
        });
    }
}
