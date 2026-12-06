namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Minimal converted-Char36 design context without an unconverted Guid mapping
/// that could add the required model namespace as a side effect.
/// </summary>
public sealed class Char36SeedOnlyDesignContext : DbContext
{
    /// <summary>
    /// Creates the converted-Char36-only design context.
    /// </summary>
    public Char36SeedOnlyDesignContext(
        DbContextOptions<Char36SeedOnlyDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<Char36SeedOnlyDesignRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.HasData(
                new Char36SeedOnlyDesignRecord
                {
                    Id = new Guid("ef538fc8-d6f4-46d1-8b4e-6c8b26ab8137"),
                    Name = "seeded",
                });
        });
    }
}
