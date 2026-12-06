namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for mixed default and property-level Guid formats.
/// </summary>
public sealed class MixedGuidDesignContext : DbContext
{
    /// <summary>
    /// Creates the mixed Guid design context.
    /// </summary>
    public MixedGuidDesignContext(
        DbContextOptions<MixedGuidDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<MixedGuidDesignRecord>(entity =>
        {
            entity.ToTable("MixedGuidDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.BinaryReference)
                .HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

            entity
                .HasIndex(record => new
                {
                    record.Name,
                    record.BinaryReference,
                })
                .HasDatabaseName("IX_MixedGuidDesignRecords_Name_BinaryReference")
                .HasPrefixLength(16, 0);
        });
    }
}
