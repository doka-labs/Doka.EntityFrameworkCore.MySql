namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for provider-owned Guid seed values across supported storage formats.
/// </summary>
public sealed class GuidSeedDesignContext : DbContext
{
    /// <summary>
    /// Creates the Guid seed design context.
    /// </summary>
    public GuidSeedDesignContext(
        DbContextOptions<GuidSeedDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<GuidSeedDesignRecord>(entity =>
        {
            entity.ToTable("GuidSeedDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.ExplicitChar36)
                .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

            entity
                .Property(record => record.Binary16)
                .HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

            entity
                .Property(record => record.DefaultChar36)
                .HasDefaultValue(new Guid("27caab1e-a588-4dcc-bace-fef7cf47e1fd"));

            entity
                .Property(record => record.DefaultBinary16)
                .HasMySqlGuidFormat(MySqlGuidFormat.Binary16)
                .HasDefaultValue(new Guid("5c855603-622d-4bee-b232-f74f63026caf"));

            entity
                .Property(record => record.OptionalDefaultChar36)
                .HasDefaultValue(new Guid("19bbd2b4-6a65-4469-bfaa-6ed3d4c19d81"));

            entity
                .Property(record => record.EmptyDefaultChar36)
                .HasDefaultValue(Guid.Empty);

            entity.HasData(
                new GuidSeedDesignRecord
                {
                    Id = new Guid("bf1da273-beed-4197-ab57-4cf8395244d4"),
                    ExplicitChar36 = new Guid("5153b4e4-0158-4641-b387-433631824557"),
                    Binary16 = new Guid("89a78261-ea26-494e-a520-b518f51ed3d1"),
                    OptionalChar36 = new Guid("1e15bed0-86cb-408e-b1cf-08952340a095"),
                    DefaultChar36 = new Guid("e120f559-9af1-427a-bb5a-ded4877796ac"),
                    DefaultBinary16 = new Guid("9baf398b-0c24-46fe-b841-d50037246dfc"),
                    OptionalDefaultChar36 = new Guid("3f5f76c1-8dd0-4462-af89-9ca8ee53706e"),
                    EmptyDefaultChar36 = new Guid("4e888833-56a7-40de-83e9-21ad53fb6d1a"),
                    Name = "seeded",
                },
                new GuidSeedDesignRecord
                {
                    Id = new Guid("a5e91c65-450d-47fa-9683-b6471d3df651"),
                    ExplicitChar36 = new Guid("1e326748-be2c-4856-bf8d-cffc79c192cf"),
                    Binary16 = new Guid("79cf7ff0-1bb0-4007-8ef4-b345386a6f41"),
                    OptionalChar36 = null,
                    DefaultChar36 = new Guid("bd45b993-2736-4592-905b-c6e8e3913177"),
                    DefaultBinary16 = new Guid("7af4be5f-2999-4c3e-a246-edb247ec8a7e"),
                    OptionalDefaultChar36 = null,
                    EmptyDefaultChar36 = Guid.Empty,
                    Name = "nullable",
                });
        });

        modelBuilder.Entity<GuidSeedDependentRecord>(entity =>
        {
            entity.ToTable("GuidSeedDependentRecords");
            entity.HasKey(record => record.Id);
            entity
                .HasOne(record => record.Principal)
                .WithMany(record => record.RequiredDependents)
                .HasForeignKey(record => record.PrincipalId)
                .OnDelete(DeleteBehavior.Cascade);

            entity
                .HasOne(record => record.OptionalPrincipal)
                .WithMany(record => record.OptionalDependents)
                .HasForeignKey(record => record.OptionalPrincipalId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasData(
                new GuidSeedDependentRecord
                {
                    Id = 1,
                    PrincipalId = new Guid("bf1da273-beed-4197-ab57-4cf8395244d4"),
                    OptionalPrincipalId = new Guid("a5e91c65-450d-47fa-9683-b6471d3df651"),
                    Name = "related",
                },
                new GuidSeedDependentRecord
                {
                    Id = 2,
                    PrincipalId = new Guid("a5e91c65-450d-47fa-9683-b6471d3df651"),
                    OptionalPrincipalId = null,
                    Name = "nullable-related",
                });
        });
    }
}
