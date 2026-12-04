namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for generated MySQL-family invisible-column migration models.
/// </summary>
public sealed class InvisibleColumnDesignContext : DbContext
{
    /// <summary>
    /// Creates the test context.
    /// </summary>
    public InvisibleColumnDesignContext(
        DbContextOptions<InvisibleColumnDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<InvisibleColumnDesignRecord>(entity =>
        {
            entity.ToTable("InvisibleColumnDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.HiddenValue)
                .HasDefaultValue(string.Empty)
                .IsInvisible();

            entity
                .Property(record => record.VisibleValue)
                .IsInvisible(false);
        });
    }
}
