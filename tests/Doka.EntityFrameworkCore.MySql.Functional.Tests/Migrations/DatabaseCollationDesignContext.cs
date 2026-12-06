namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for generated database-default migration metadata.
/// </summary>
public sealed class DatabaseCollationDesignContext : DbContext
{
    /// <summary>
    /// Creates the database-default design-time context.
    /// </summary>
    public DatabaseCollationDesignContext(
        DbContextOptions<DatabaseCollationDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder
            .HasCharSet("utf8mb4")
            .UseCollation("utf8mb4_unicode_ci");

        modelBuilder.Entity<DatabaseCollationDesignRecord>(entity =>
        {
            entity.ToTable("DatabaseCollationDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.Name)
                .HasMaxLength(64);
        });
    }
}
