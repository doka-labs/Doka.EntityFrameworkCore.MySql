namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for discriminator-completeness design-time models.
/// </summary>
public sealed class DiscriminatorCompletenessDesignContext : DbContext
{
    /// <summary>
    /// Creates the discriminator-completeness design context.
    /// </summary>
    public DiscriminatorCompletenessDesignContext(
        DbContextOptions<DiscriminatorCompletenessDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<IncompleteDiscriminatorDesignRecord>(entity =>
        {
            entity.ToTable("IncompleteDiscriminatorDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .HasDiscriminator<string>("Discriminator")
                .HasValue<IncompleteKnownDiscriminatorDesignRecord>("Known")
                .IsComplete(false);
        });

        modelBuilder.Entity<CompleteDiscriminatorDesignRecord>(entity =>
        {
            entity.ToTable("CompleteDiscriminatorDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .HasDiscriminator<string>("Discriminator")
                .HasValue<CompleteKnownDiscriminatorDesignRecord>("Known");
        });

        modelBuilder.Entity<ConvertedDiscriminatorDesignRecord>(entity =>
        {
            entity.ToTable("ConvertedDiscriminatorDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .HasDiscriminator<DesignDiscriminator>("Discriminator")
                .HasValue<KnownConvertedDiscriminatorDesignRecord>(DesignDiscriminator.Known)
                .IsComplete(false);

            entity
                .Property<DesignDiscriminator>("Discriminator")
                .HasConversion<DesignEnumValueConverter<DesignDiscriminator>>()
                .HasMaxLength(1)
                .IsFixedLength();
        });

        modelBuilder.Entity<KnownChildConfiguredConvertedDiscriminatorDesignRecord>(entity =>
        {
            entity.HasBaseType<ChildConfiguredConvertedDiscriminatorDesignRecord>();
            entity
                .HasDiscriminator<DesignDiscriminator>(
                    nameof(ChildConfiguredConvertedDiscriminatorDesignRecord.Discriminator))
                .HasValue<KnownChildConfiguredConvertedDiscriminatorDesignRecord>(DesignDiscriminator.Known);
        });

        modelBuilder.Entity<ChildConfiguredConvertedDiscriminatorDesignRecord>(entity =>
        {
            entity.ToTable("ChildConfiguredConvertedDiscriminatorDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.Discriminator)
                .HasConversion<DesignEnumValueConverter<DesignDiscriminator>>()
                .HasMaxLength(1)
                .IsFixedLength();

            entity.Metadata.SetDiscriminatorMappingComplete(false);
        });

        modelBuilder.Entity<IntDiscriminatorDesignRecord>(entity =>
        {
            entity.ToTable("IntDiscriminatorDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .HasDiscriminator<int>("Discriminator")
                .HasValue<KnownIntDiscriminatorDesignRecord>(7);
        });

        modelBuilder.Entity<EnumDiscriminatorDesignRecord>(entity =>
        {
            entity.ToTable("EnumDiscriminatorDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .HasDiscriminator<NativeDesignDiscriminator>("Discriminator")
                .HasValue<KnownEnumDiscriminatorDesignRecord>(NativeDesignDiscriminator.Known);
        });
    }
}
