namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class GuidSeedIntegrationContext : DbContext
{
    /// <summary>
    /// Initializes the GuidSeedIntegrationContext fixture.
    /// </summary>
    public GuidSeedIntegrationContext(
        DbContextOptions<GuidSeedIntegrationContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.HasCharSet("utf8mb4");

        modelBuilder.Entity<GuidSeedIntegrationPrincipal>(entity =>
        {
            entity.ToTable(GuidSeedIntegrationContract.PrincipalTable);
            entity.HasKey(principal => principal.Id);
            entity
                .Property(principal => principal.Binary16)
                .HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

            entity.HasData(
                new GuidSeedIntegrationPrincipal
                {
                    Id = new Guid("bf1da273-beed-4197-ab57-4cf8395244d4"),
                    Binary16 = new Guid("89a78261-ea26-494e-a520-b518f51ed3d1"),
                    OptionalChar36 = new Guid("1e15bed0-86cb-408e-b1cf-08952340a095"),
                    Name = "first",
                },
                new GuidSeedIntegrationPrincipal
                {
                    Id = new Guid("a5e91c65-450d-47fa-9683-b6471d3df651"),
                    Binary16 = new Guid("79cf7ff0-1bb0-4007-8ef4-b345386a6f41"),
                    OptionalChar36 = null,
                    Name = "second",
                });
        });

        modelBuilder.Entity<GuidSeedIntegrationDependent>(entity =>
        {
            entity.ToTable(GuidSeedIntegrationContract.DependentTable);
            entity.HasKey(dependent => dependent.Id);
            entity
                .HasOne(dependent => dependent.Principal)
                .WithMany(principal => principal.RequiredDependents)
                .HasForeignKey(dependent => dependent.PrincipalId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(dependent => dependent.OptionalPrincipal)
                .WithMany(principal => principal.OptionalDependents)
                .HasForeignKey(dependent => dependent.OptionalPrincipalId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasData(
                new GuidSeedIntegrationDependent
                {
                    Id = 1,
                    PrincipalId = new Guid("bf1da273-beed-4197-ab57-4cf8395244d4"),
                    OptionalPrincipalId = new Guid("a5e91c65-450d-47fa-9683-b6471d3df651"),
                    Name = "related",
                },
                new GuidSeedIntegrationDependent
                {
                    Id = 2,
                    PrincipalId = new Guid("a5e91c65-450d-47fa-9683-b6471d3df651"),
                    OptionalPrincipalId = null,
                    Name = "nullable-related",
                });
        });
    }
}
