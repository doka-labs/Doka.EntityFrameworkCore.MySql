namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for an application-owned Guid-to-string seed converter.
/// </summary>
public sealed class ApplicationGuidSeedDesignContext : DbContext
{
    /// <summary>
    /// Creates the application-converter seed design context.
    /// </summary>
    public ApplicationGuidSeedDesignContext(
        DbContextOptions<ApplicationGuidSeedDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<ApplicationGuidSeedDesignRecord>(entity =>
        {
            entity.ToTable("ApplicationGuidSeedDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.Id)
                .HasConversion<string>()
                .HasDefaultValue(new Guid("89a78261-ea26-494e-a520-b518f51ed3d1"));

            entity.HasData(
                new ApplicationGuidSeedDesignRecord
                {
                    Id = new Guid("89a78261-ea26-494e-a520-b518f51ed3d1"),
                    Name = "application-converted",
                });
        });
    }
}
