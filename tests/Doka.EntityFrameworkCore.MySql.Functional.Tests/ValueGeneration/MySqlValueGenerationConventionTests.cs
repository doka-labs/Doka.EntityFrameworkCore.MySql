namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Regression coverage for <c>MySqlValueGenerationConvention</c>: integer primary keys must
/// default to <c>AUTO_INCREMENT</c>, but a user-set <c>ValueGeneratedNever()</c> must be
/// respected and produce an integer column without <c>AUTO_INCREMENT</c>. The earlier
/// convention shape unconditionally overrode the user-set facet, breaking every consumer
/// that managed primary keys explicitly (HasData seed, multi-tenant id assignment,
/// imported-data migration). This regression test pins both paths so the override cannot
/// silently come back.
/// </summary>
public sealed class MySqlValueGenerationConventionTests
{
    /// <summary>
    /// Default integer-key entity (no <c>ValueGeneratedNever</c>) is annotated with the
    /// AutoIncrement value-generation strategy and a <c>ValueGenerated.OnAdd</c> facet,
    /// which the migration DDL surface translates into <c>AUTO_INCREMENT</c> on the
    /// emitted column declaration.
    /// </summary>
    [Fact]
    public void Default_integer_primary_key_is_marked_for_AUTO_INCREMENT()
    {
        // Arrange
        using var context = new ConventionContext();

        // Act
        var entityType = context.Model.FindEntityType(typeof(DefaultKeyEntity))!;
        var idProperty = entityType.FindProperty(nameof(DefaultKeyEntity.Id))!;

        // Assert
        Assert.Equal(ValueGenerated.OnAdd, idProperty.ValueGenerated);
        Assert.Equal(MySqlValueGenerationStrategy.AutoIncrement, idProperty.GetMySqlValueGenerationStrategy());
    }

    /// <summary>
    /// Property explicitly opted out of value generation via <c>ValueGeneratedNever()</c>
    /// (or equivalent) must NOT receive AUTO_INCREMENT on its Id column. This is the
    /// production-critical contract for callers that assign their own primary keys
    /// (HasData seeds, multi-tenant Id strategies, imported-data migrations).
    /// </summary>
    [Fact]
    public void ValueGeneratedNever_integer_primary_key_does_not_emit_AUTO_INCREMENT()
    {
        // Arrange
        using var context = new ConventionContext();

        // Act
        var entityType = context.Model.FindEntityType(typeof(ExplicitKeyEntity))!;
        var idProperty = entityType.FindProperty(nameof(ExplicitKeyEntity.Id))!;

        // Assert
        Assert.Equal(ValueGenerated.Never, idProperty.ValueGenerated);
        Assert.Equal(MySqlValueGenerationStrategy.None, idProperty.GetMySqlValueGenerationStrategy());
    }

    /// <summary>
    /// Ordinary non-generated properties retain the explicit provider <c>None</c>
    /// strategy used by migration snapshots.
    /// </summary>
    [Fact]
    public void Convention_non_generated_property_retains_none_strategy()
    {
        // Arrange
        using var context = new ConventionContext();

        // Act
        var property = context.Model
            .FindEntityType(typeof(DefaultKeyEntity))!
            .FindProperty(nameof(DefaultKeyEntity.Name))!;

        // Assert
        Assert.Equal(ValueGenerated.Never, property.ValueGenerated);
        Assert.Equal(MySqlValueGenerationStrategy.None, property.GetMySqlValueGenerationStrategy());
    }

    /// <summary>
    /// An integer model key converted to text is not an integer store column
    /// and therefore cannot use MySQL AUTO_INCREMENT.
    /// </summary>
    [Fact]
    public void Integer_key_converted_to_text_does_not_emit_AUTO_INCREMENT()
    {
        // Arrange
        using var context = new ConventionContext();

        // Act
        var entityType = context.Model
            .FindEntityType(typeof(ConvertedKeyEntity))!;

        var idProperty = entityType
            .FindProperty(nameof(ConvertedKeyEntity.Id))!;

        var script = context.Database.GenerateCreateScript();

        // Assert
        Assert.Equal("varchar(64)", idProperty.GetColumnType());
        Assert.Null(idProperty.GetMySqlValueGenerationStrategy());
        Assert.DoesNotContain(
            "`Id` varchar(64) NOT NULL AUTO_INCREMENT",
            script,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Store-side integer conversions and integer-backed enums retain native
    /// AUTO_INCREMENT generation.
    /// </summary>
    [Fact]
    public void Integer_store_representations_use_AUTO_INCREMENT()
    {
        // Arrange
        using var context = new ConventionContext();
        var convertedProperty = context.Model
            .FindEntityType(typeof(LongToIntKeyEntity))!
            .FindProperty(nameof(LongToIntKeyEntity.Id))!;

        // Act
        var enumProperty = context.Model
            .FindEntityType(typeof(EnumKeyEntity))!
            .FindProperty(nameof(EnumKeyEntity.Id))!;

        // Assert
        Assert.Equal(
            MySqlValueGenerationStrategy.AutoIncrement,
            convertedProperty.GetMySqlValueGenerationStrategy());

        Assert.Equal(
            MySqlValueGenerationStrategy.AutoIncrement,
            enumProperty.GetMySqlValueGenerationStrategy());
    }

    /// <summary>
    /// A relational default is a distinct store-generation contract and must
    /// not be replaced with AUTO_INCREMENT merely because the property is an
    /// integer member of a composite primary key.
    /// </summary>
    [Fact]
    public void Defaulted_composite_key_member_does_not_use_AUTO_INCREMENT()
    {
        // Arrange
        using var context = new ConventionContext();

        // Act
        var property = context.Model
            .FindEntityType(typeof(DefaultedCompositeKeyEntity))!
            .FindProperty(nameof(DefaultedCompositeKeyEntity.PrimaryGroup))!;

        var ddl = context.Database.GenerateCreateScript();

        // Assert
        Assert.Null(property.GetMySqlValueGenerationStrategy());
        Assert.DoesNotContain(
            "`PrimaryGroup` int NOT NULL AUTO_INCREMENT",
            ddl,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// A late <c>HasKey("Id")</c> override on an <c>OwnsMany</c> element can
    /// leave EF's convention-level value-generation facet at
    /// <c>ValueGenerated.Never</c>. The provider must still recognize the
    /// sole non-owner integer key as generated and emit the leading index
    /// required by MySQL-family engines.
    /// </summary>
    [Fact]
    public void Owned_collection_shadow_key_uses_AUTO_INCREMENT()
    {
        // Arrange
        using var context = new ConventionContext();

        // Act
        var property = context
            .Model
            .GetEntityTypes()
            .Single(entityType => entityType.ClrType == typeof(OwnedCollectionElement))
            .FindProperty("Id")!;

        var script = context.Database.GenerateCreateScript();

        // Assert
        Assert.Equal(
            MySqlValueGenerationStrategy.AutoIncrement,
            property.GetMySqlValueGenerationStrategy());

        Assert.Contains(
            "`Id` int NOT NULL AUTO_INCREMENT",
            script,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// A generated integer that follows its owner foreign key in a composite
    /// primary key needs a separate leading index without changing the logical
    /// primary-key order.
    /// </summary>
    [Fact]
    public void Composite_owned_collection_key_gets_supporting_index()
    {
        // Arrange
        using var context = new ConventionContext();

        // Act
        var script = context.Database.GenerateCreateScript();

        // Assert
        Assert.Contains(
            "INDEX (`Id`)",
            script,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Explicit Guid-to-string converters remain authoritative for both sides
    /// of a nullable foreign key.
    /// </summary>
    [Fact]
    public void Guid_to_string_foreign_key_uses_one_compatible_store_type()
    {
        // Arrange
        using var context = new ConventionContext();
        var principalProperty = context.Model
            .FindEntityType(typeof(GuidStringPrincipal))!
            .FindProperty(nameof(GuidStringPrincipal.Id))!;

        // Act
        var dependentProperty = context.Model
            .FindEntityType(typeof(GuidStringDependent))!
            .FindProperty(nameof(GuidStringDependent.PrincipalId))!;

        // Assert
        Assert.Equal("varchar(36)", principalProperty.GetColumnType());
        Assert.Equal(principalProperty.GetColumnType(), dependentProperty.GetColumnType());
        Assert.NotNull(
            principalProperty.GetTypeMapping()
                .Converter);

        Assert.NotNull(
            dependentProperty.GetTypeMapping()
                .Converter);
    }

    private sealed class ExplicitKeyEntity
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class DefaultKeyEntity
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class ConvertedKeyEntity
    {
        public int Id { get; init; }
    }

    private sealed class LongToIntKeyEntity
    {
        public long Id { get; init; }
    }

    private sealed class EnumKeyEntity
    {
        public ConventionKey Id { get; init; }
    }

    private sealed class DefaultedCompositeKeyEntity
    {
        public int TargetId { get; init; }

        public int SourceId { get; init; }

        public int PrimaryGroup { get; init; }
    }

    private sealed class OwnedCollectionOwner
    {
        public int Id { get; init; }

        public ICollection<OwnedCollectionElement> Elements { get; } =
            new List<OwnedCollectionElement>();

        public ICollection<CompositeOwnedCollectionElement> CompositeElements { get; } =
            new List<CompositeOwnedCollectionElement>();
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class OwnedCollectionElement
    {
        public string Name { get; set; } = string.Empty;
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class CompositeOwnedCollectionElement
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class GuidStringPrincipal
    {
        public Guid Id { get; init; }

        public ICollection<GuidStringDependent> Dependents { get; } =
            new List<GuidStringDependent>();
    }

    private sealed class GuidStringDependent
    {
        public int Id { get; init; }

        public Guid? PrincipalId { get; init; }

        public GuidStringPrincipal? Principal { get; init; }
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private enum ConventionKey
    {
        First,
        Second,
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class ConventionContext : DbContext
    {
        public DbSet<DefaultKeyEntity> DefaultKeyEntities => Set<DefaultKeyEntity>();

        public DbSet<ExplicitKeyEntity> ExplicitKeyEntities => Set<ExplicitKeyEntity>();

        public DbSet<ConvertedKeyEntity> ConvertedKeyEntities => Set<ConvertedKeyEntity>();

        public DbSet<LongToIntKeyEntity> LongToIntKeyEntities => Set<LongToIntKeyEntity>();

        public DbSet<EnumKeyEntity> EnumKeyEntities => Set<EnumKeyEntity>();

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder
        ) => optionsBuilder
            .UseTransientInternalServiceProvider()
            .UseMySql(
                "Server=127.0.0.1;Database=doka_convention_probe;User ID=root;Password=root;",
                MySqlServerVersion.MySql(new Version(8, 4, 0)));

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<DefaultKeyEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.Name)
                    .IsRequired();
            });

            modelBuilder.Entity<ExplicitKeyEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.Id)
                    .ValueGeneratedNever();

                entity
                    .Property(e => e.Name)
                    .IsRequired();
            });

            modelBuilder.Entity<ConvertedKeyEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.Id)
                    .HasConversion<string>();
            });

            modelBuilder.Entity<LongToIntKeyEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.Id)
                    .HasConversion<int>();
            });

            modelBuilder.Entity<EnumKeyEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.Id)
                    .ValueGeneratedOnAdd();
            });

            modelBuilder.Entity<DefaultedCompositeKeyEntity>(entity =>
            {
                entity.HasKey(e => new
                {
                    e.TargetId,
                    e.SourceId,
                    e.PrimaryGroup,
                });

                entity
                    .Property(e => e.PrimaryGroup)
                    .HasDefaultValue(1);
            });

            modelBuilder.Entity<OwnedCollectionOwner>(entity =>
            {
                entity.OwnsMany(
                    e => e.Elements,
                    owned =>
                    {
                        owned.HasKey("Id");
                        owned
                            .Property(e => e.Name)
                            .IsRequired();
                    });

                entity.OwnsMany(
                    e => e.CompositeElements,
                    owned =>
                    {
                        owned
                            .WithOwner()
                            .HasForeignKey("OwnerId");

                        owned
                            .Property<int>("Id")
                            .ValueGeneratedOnAdd();

                        owned.HasKey("OwnerId", "Id");
                        owned
                            .Property(e => e.Name)
                            .IsRequired();
                    });
            });

            modelBuilder.Entity<GuidStringPrincipal>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.Id)
                    .HasConversion<string>();
            });

            modelBuilder.Entity<GuidStringDependent>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.PrincipalId)
                    .HasConversion<string?>();

                entity
                    .HasOne(e => e.Principal)
                    .WithMany(e => e.Dependents)
                    .HasForeignKey(e => e.PrincipalId);
            });
        }
    }
}
