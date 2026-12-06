namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for generated provider-native MariaDB UUID migration models.
/// </summary>
public sealed class MariaDbUuidDesignContext : DbContext
{
    /// <summary>
    /// Creates the native UUID design context.
    /// </summary>
    public MariaDbUuidDesignContext(
        DbContextOptions<MariaDbUuidDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<MariaDbUuidDesignRecord>(entity =>
        {
            entity.ToTable("MariaDbUuidDesignRecords");
            entity.HasKey(record => record.Id);
            entity.HasData(
                new MariaDbUuidDesignRecord
                {
                    Id = new Guid("bf1da273-beed-4197-ab57-4cf8395244d4"),
                    OptionalId = null,
                });
        });
    }
}
