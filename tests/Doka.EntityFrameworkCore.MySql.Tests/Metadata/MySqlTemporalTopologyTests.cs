namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>
/// Verifies temporal contracts whose correctness depends on the relational model topology.
/// </summary>
public sealed class MySqlTemporalTopologyTests
{
    private static readonly MySqlServerVersion s_mariaDb114 =
        MySqlServerVersion.MariaDb(new Version(11, 4, 0));

    /// <summary>
    /// Convention-created many-to-many join rows remain part of a fully temporal graph.
    /// </summary>
    [Fact]
    public void Implicit_many_to_many_join_between_temporal_entities_is_temporal()
    {
        // Arrange
        using var context = CreateContext<ManyToManyConfiguration>();

        // Act
        var left = context.Model.FindEntityType(typeof(TemporalLeft))!;

        var actual = left.GetSkipNavigations();

        // Assert
        var joinEntityType = Assert.Single(actual)
            .JoinEntityType;

        Assert.True(joinEntityType.IsMySqlTemporal());
        Assert.NotNull(joinEntityType.FindProperty("PeriodStart"));
        Assert.NotNull(joinEntityType.FindProperty("PeriodEnd"));
    }

    /// <summary>
    /// Every EF entity sharing a physical temporal table must declare the same contract.
    /// </summary>
    [Fact]
    public void Current_only_owned_entity_cannot_share_temporal_table()
    {
        // Arrange
        using var context = CreateContext<CurrentOwnedConfiguration>();

        // WHY: This expression is built and evaluated inside the method, before the using scope of the
        // captured resource ends.
        // ReSharper disable once AccessToDisposedClosure
        void Act() => _ = context.Model;

        // Act
        var recordedException = Record.Exception(Act);

        // Assert
        var exception = Assert.IsType<InvalidOperationException>(recordedException);
        Assert.Contains(
            "Every entity type sharing table 'TemporalOwners' must use the same temporal mapping",
            exception.Message,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Convention-owned rows sharing a temporal table inherit its complete physical contract.
    /// </summary>
    [Fact]
    public void Implicit_owned_mapping_inherits_shared_temporal_table_contract()
    {
        // Arrange
        using var context = CreateContext<ImplicitTemporalOwnedConfiguration>();

        // Act
        var owner = context.Model.FindEntityType(typeof(TemporalOwner))!;

        var actual = owner.GetNavigations();

        // Assert
        var owned = Assert.Single(actual)
            .TargetEntityType;

        var storeObject = StoreObjectIdentifier.Table("TemporalOwners", schema: null);
        Assert.True(owned.IsMySqlTemporal());
        Assert.Equal("TemporalOwnerHistory", owned.GetMySqlTemporalHistoryTableName());
        Assert.Equal("ValidFrom", owned.GetMySqlTemporalPeriodStartPropertyName());
        Assert.Equal("ValidTo", owned.GetMySqlTemporalPeriodEndPropertyName());
        Assert.Equal("valid_from", owned.FindProperty("ValidFrom")!.GetColumnName(storeObject));
        Assert.Equal("valid_to", owned.FindProperty("ValidTo")!.GetColumnName(storeObject));
    }

    /// <summary>
    /// Owned rows stored in a separate table remain current-only unless configured otherwise.
    /// </summary>
    [Fact]
    public void Separately_mapped_owned_entity_does_not_inherit_temporal_contract()
    {
        // Arrange
        using var context = CreateContext<SeparateOwnedConfiguration>();

        // Act
        var owner = context.Model.FindEntityType(typeof(TemporalOwner))!;

        var actual = owner.GetNavigations();

        // Assert
        var owned = Assert.Single(actual)
            .TargetEntityType;

        Assert.True(owner.IsMySqlTemporal());
        Assert.False(owned.IsMySqlTemporal());
        Assert.Equal("TemporalOwnerDetails", owned.GetTableName());
    }

    /// <summary>
    /// The table-splitting exemption does not permit a physical MySQL cascade to bypass
    /// history triggers on a separately stored temporal owned type.
    /// </summary>
    [Fact]
    public void Separately_mapped_temporal_owned_entity_still_rejects_mysql_cascade()
    {
        // Arrange
        using var context = CreateContext<SeparateTemporalOwnedConfiguration>(
            MySqlServerVersion.MySql(new Version(8, 4, 0)));

        // WHY: This expression is built and evaluated inside the method, before the using scope of the
        // captured resource ends.
        // ReSharper disable once AccessToDisposedClosure
        void Act() => _ = context.Model;

        // Act
        var recordedException = Record.Exception(Act);

        // Assert
        var exception = Assert.IsType<InvalidOperationException>(recordedException);
        Assert.Contains("cannot use database delete behavior 'Cascade'", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Explicitly aligned owner and owned metadata produce one valid table contract.
    /// </summary>
    [Fact]
    public void Matching_owned_temporal_mapping_can_share_table()
    {
        // Arrange
        using var context = CreateContext<TemporalOwnedConfiguration>();

        // Act
        var owner = context.Model.FindEntityType(typeof(TemporalOwner))!;

        var actual = owner.GetNavigations();

        // Assert
        var owned = Assert.Single(actual)
            .TargetEntityType;

        Assert.True(owner.IsMySqlTemporal());
        Assert.True(owned.IsMySqlTemporal());
        Assert.Equal(
            owner.GetMySqlTemporalPeriodStartPropertyName(),
            owned.GetMySqlTemporalPeriodStartPropertyName());

        Assert.Equal(
            owner.GetMySqlTemporalPeriodEndPropertyName(),
            owned.GetMySqlTemporalPeriodEndPropertyName());
    }

    /// <summary>
    /// A TPH hierarchy remains valid because all entity types use one physical table.
    /// </summary>
    [Fact]
    public void Tph_hierarchy_can_share_temporal_table()
    {
        // Arrange
        using var context = CreateContext<TphConfiguration>();

        // Act
        var root = context.Model.FindEntityType(typeof(TemporalAnimal))!;
        var derived = context.Model.FindEntityType(typeof(TemporalDog))!;

        var actual = root.GetTableName();

        // Assert
        Assert.Equal("TemporalAnimals", actual);
        Assert.Equal(root.GetTableName(), derived.GetTableName());
        Assert.True(root.IsMySqlTemporal());
        Assert.True(derived.IsMySqlTemporal());
    }

    /// <summary>
    /// A TPT hierarchy gives every physical table an independent period contract.
    /// </summary>
    [Fact]
    public void Tpt_hierarchy_propagates_temporal_metadata_to_each_table()
    {
        // Arrange
        using var context = CreateContext<TptConfiguration>();

        // Act
        var root = context.Model.FindEntityType(typeof(TemporalAnimal))!;
        var derived = context.Model.FindEntityType(typeof(TemporalDog))!;
        var rootPeriodStart = root.GetMySqlTemporalPeriodStartPropertyName()!;
        var derivedPeriodStart = derived.GetMySqlTemporalPeriodStartPropertyName()!;
        var derivedStoreObject = StoreObjectIdentifier.Table("TemporalDogs", schema: null);

        var actual = derived.GetForeignKeys();

        // Assert
        var baseLink = Assert.Single(actual, foreignKey => foreignKey.IsBaseLinking());
        Assert.True(root.IsMySqlTemporal());
        Assert.True(derived.IsMySqlTemporal());
        Assert.NotEqual(rootPeriodStart, derivedPeriodStart);
        Assert.Equal(DeleteBehavior.NoAction, baseLink.DeleteBehavior);
        Assert.Equal(
            MySqlTemporalMetadata.DefaultPeriodStartPropertyName,
            derived.FindProperty(derivedPeriodStart)!.GetColumnName(derivedStoreObject));
    }

    /// <summary>
    /// A temporal TPC branch makes every concrete union branch temporal.
    /// </summary>
    [Fact]
    public void Tpc_hierarchy_propagates_temporal_metadata_to_each_branch()
    {
        // Arrange
        using var context = CreateContext<TpcConfiguration>();

        // Act
        var dog = context.Model.FindEntityType(typeof(TemporalDog))!;
        var cat = context.Model.FindEntityType(typeof(TemporalCat))!;
        var catPeriodStart = cat.GetMySqlTemporalPeriodStartPropertyName()!;
        var catStoreObject = StoreObjectIdentifier.Table("TemporalCats", schema: null);

        var actual = dog.IsMySqlTemporal();

        // Assert
        Assert.True(actual);
        Assert.True(cat.IsMySqlTemporal());
        Assert.Equal(
            MySqlTemporalMetadata.DefaultPeriodStartPropertyName,
            cat.FindProperty(catPeriodStart)!.GetColumnName(catStoreObject));
    }

    private static TopologyContext<TConfiguration> CreateContext<TConfiguration>(
        MySqlServerVersion? serverVersion = null
    )
        where TConfiguration : ITopologyConfiguration, new()
    {
        var options = new DbContextOptionsBuilder<TopologyContext<TConfiguration>>()
            .UseMySql(
                "Server=localhost;Database=doka;User ID=root;Password=password;",
                serverVersion ?? s_mariaDb114)
            .Options;

        return new TopologyContext<TConfiguration>(options);
    }

    private static void ConfigureOwner(
        ModelBuilder modelBuilder,
        OwnedTemporalMapping ownedTemporalMapping
    )
    {
        modelBuilder.Entity<TemporalOwner>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.ToTable(
                "TemporalOwners",
                table => table.IsTemporal(temporal =>
                {
                    temporal.UseHistoryTable("TemporalOwnerHistory");
                    temporal
                        .HasPeriodStart("ValidFrom")
                        .HasColumnName("valid_from");

                    temporal
                        .HasPeriodEnd("ValidTo")
                        .HasColumnName("valid_to");
                }));

            entity.OwnsOne(
                item => item.Details,
                owned =>
                {
                    if (ownedTemporalMapping == OwnedTemporalMapping.SeparateTable)
                    {
                        owned.ToTable("TemporalOwnerDetails");
                    }
                    else if (ownedTemporalMapping == OwnedTemporalMapping.SeparateTemporalTable)
                    {
                        owned.ToTable("TemporalOwnerDetails", table => table.IsTemporal());
                    }
                    else if (ownedTemporalMapping != OwnedTemporalMapping.Implicit)
                    {
                        owned.ToTable(
                            "TemporalOwners",
                            table =>
                            {
                                if (ownedTemporalMapping == OwnedTemporalMapping.ExplicitCurrent)
                                {
                                    table.IsTemporal(false);

                                    return;
                                }

                                table.IsTemporal(temporal =>
                                {
                                    temporal.UseHistoryTable("TemporalOwnerHistory");
                                    temporal
                                        .HasPeriodStart("ValidFrom")
                                        .HasColumnName("valid_from");

                                    temporal
                                        .HasPeriodEnd("ValidTo")
                                        .HasColumnName("valid_to");
                                });
                            });
                    }
                });
        });
    }

    private interface ITopologyConfiguration
    {
        void Configure(
            ModelBuilder modelBuilder
        );
    }

    private sealed class ManyToManyConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TemporalLeft>(entity =>
            {
                entity.HasKey(item => item.Id);
                entity.ToTable("TemporalLefts", table => table.IsTemporal());
                entity
                    .HasMany(item => item.Rights)
                    .WithMany(item => item.Lefts);
            });

            modelBuilder.Entity<TemporalRight>(entity =>
            {
                entity.HasKey(item => item.Id);
                entity.ToTable("TemporalRights", table => table.IsTemporal());
            });
        }
    }

    private sealed class CurrentOwnedConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        ) => ConfigureOwner(modelBuilder, OwnedTemporalMapping.ExplicitCurrent);
    }

    private sealed class ImplicitTemporalOwnedConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        ) => ConfigureOwner(modelBuilder, OwnedTemporalMapping.Implicit);
    }

    private sealed class TemporalOwnedConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        ) => ConfigureOwner(modelBuilder, OwnedTemporalMapping.ExplicitTemporal);
    }

    private sealed class SeparateOwnedConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        ) => ConfigureOwner(modelBuilder, OwnedTemporalMapping.SeparateTable);
    }

    private sealed class SeparateTemporalOwnedConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        ) => ConfigureOwner(modelBuilder, OwnedTemporalMapping.SeparateTemporalTable);
    }

    private sealed class TphConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TemporalAnimal>(entity =>
            {
                entity.HasKey(item => item.Id);
                entity.ToTable("TemporalAnimals", table => table.IsTemporal());
                entity.HasDiscriminator<string>("AnimalType");
            });

            modelBuilder.Entity<TemporalDog>();
        }
    }

    private sealed class TptConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TemporalAnimal>(entity =>
            {
                entity.HasKey(item => item.Id);
                entity.UseTptMappingStrategy();
                entity.ToTable("TemporalAnimals", table => table.IsTemporal());
            });

            modelBuilder
                .Entity<TemporalDog>()
                .ToTable("TemporalDogs");
        }
    }

    private sealed class TpcConfiguration : ITopologyConfiguration
    {
        public void Configure(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TemporalAnimal>(entity =>
            {
                entity.HasKey(item => item.Id);
                entity.UseTpcMappingStrategy();
            });

            modelBuilder
                .Entity<TemporalDog>()
                .ToTable("TemporalDogs", table => table.IsTemporal());

            modelBuilder
                .Entity<TemporalCat>()
                .ToTable("TemporalCats");
        }
    }

    private enum OwnedTemporalMapping
    {
        Implicit,
        ExplicitCurrent,
        ExplicitTemporal,
        SeparateTable,
        SeparateTemporalTable,
    }

    private sealed class TopologyContext<TConfiguration> : DbContext
        where TConfiguration : ITopologyConfiguration, new()
    {
        public TopologyContext(
            DbContextOptions<TopologyContext<TConfiguration>> options
        ) : base(options) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => new TConfiguration().Configure(modelBuilder);
    }

    private sealed class TemporalLeft
    {
        public int Id { get; init; }

        public List<TemporalRight> Rights { get; } = [];
    }

    private sealed class TemporalRight
    {
        public int Id { get; init; }

        public List<TemporalLeft> Lefts { get; } = [];
    }

    private sealed class TemporalOwner
    {
        public int Id { get; init; }

        public OwnedDetails Details { get; init; } = new();
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class OwnedDetails
    {
        public string Description { get; set; } = null!;
    }

    private abstract class TemporalAnimal
    {
        public int Id { get; init; }
    }

    private sealed class TemporalDog : TemporalAnimal
    {
        public string Breed { get; init; } = null!;
    }

    private sealed class TemporalCat : TemporalAnimal
    {
        public string CoatColor { get; init; } = null!;
    }
}
