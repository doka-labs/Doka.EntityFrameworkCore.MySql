namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class SpatialSeedIntegrationContext : DbContext
{
    /// <summary>
    /// Initializes the SpatialSeedIntegrationContext fixture.
    /// </summary>
    public SpatialSeedIntegrationContext(
        DbContextOptions<SpatialSeedIntegrationContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<SpatialSeedIntegrationRecord>(entity =>
        {
            entity.ToTable(SpatialSeedIntegrationContract.Table);
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.Location)
                .HasSrid(4326);

            entity.HasData(
                new SpatialSeedIntegrationRecord
                {
                    Id = 1,
                    Location = new Point(13.4050, 52.5200)
                    {
                        SRID = 4326,
                    },
                });
        });
    }
}
