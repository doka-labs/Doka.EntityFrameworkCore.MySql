namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>Contains the models responsibility for MySqlGuidMigrationTests.</summary>
public sealed partial class MySqlGuidMigrationTests
{
    private abstract class GuidMigrationContext : DbContext
    {
        protected GuidMigrationContext(
            DbContextOptions options
        ) : base(options) { }

        protected abstract MySqlGuidFormat? NativeFormat { get; }

        protected virtual bool UseApplicationBinaryConverter => false;

        protected virtual int DescriptionLength => 64;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TextGuidDocument>(entity =>
            {
                entity.ToTable("TextGuidDocuments");
                entity.HasKey(document => document.Id);
                ConfigureGuid(entity.Property(document => document.Id));
            });

            modelBuilder.Entity<TextGuidDocumentRevision>(entity =>
            {
                entity.ToTable("TextGuidDocumentRevisions");
                entity.HasKey(revision => revision.Id);
                ConfigureGuid(entity.Property(revision => revision.DocumentId));
                entity
                    .Property(revision => revision.Description)
                    .HasMaxLength(DescriptionLength);

                entity.HasIndex(revision => revision.DocumentId);
                entity
                    .HasOne(revision => revision.Document)
                    .WithMany(document => document.Revisions)
                    .HasForeignKey(revision => revision.DocumentId)
                    .HasConstraintName(ForeignKeyName)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private void ConfigureGuid(
            PropertyBuilder<Guid> property
        )
        {
            if (NativeFormat is { } format)
            {
                property.HasMySqlGuidFormat(format);

                return;
            }

            if (UseApplicationBinaryConverter)
            {
                property
                    .HasConversion(
                        guid => guid.ToByteArray(),
                        bytes => new Guid(bytes))
                    .HasColumnType("binary(16)")
                    .HasMaxLength(16)
                    .IsFixedLength();

                return;
            }

            property
                .HasConversion<string>()
                .HasColumnType("varchar(36)")
                .HasMaxLength(36)
                .IsUnicode(false);
        }
    }

    private sealed class ConvertedGuidContext
        : GuidMigrationContext
    {
        public ConvertedGuidContext(
            DbContextOptions<ConvertedGuidContext> options
        ) : base(options) { }

        protected override MySqlGuidFormat? NativeFormat => null;
    }

    private sealed class ConvertedBinaryGuidContext
        : GuidMigrationContext
    {
        public ConvertedBinaryGuidContext(
            DbContextOptions<ConvertedBinaryGuidContext> options
        ) : base(options) { }

        protected override MySqlGuidFormat? NativeFormat => null;

        protected override bool UseApplicationBinaryConverter => true;
    }

    private sealed class NativeChar36GuidContext
        : GuidMigrationContext
    {
        public NativeChar36GuidContext(
            DbContextOptions<NativeChar36GuidContext> options
        ) : base(options) { }

        protected override MySqlGuidFormat? NativeFormat => MySqlGuidFormat.Char36;
    }

    private sealed class NativeBinary16GuidContext
        : GuidMigrationContext
    {
        public NativeBinary16GuidContext(
            DbContextOptions<NativeBinary16GuidContext> options
        ) : base(options) { }

        protected override MySqlGuidFormat? NativeFormat => MySqlGuidFormat.Binary16;
    }

    private sealed class ShortDescriptionGuidContext
        : GuidMigrationContext
    {
        public ShortDescriptionGuidContext(
            DbContextOptions<ShortDescriptionGuidContext> options
        ) : base(options) { }

        protected override MySqlGuidFormat? NativeFormat => MySqlGuidFormat.Char36;
    }

    private sealed class LongDescriptionGuidContext
        : GuidMigrationContext
    {
        public LongDescriptionGuidContext(
            DbContextOptions<LongDescriptionGuidContext> options
        ) : base(options) { }

        protected override MySqlGuidFormat? NativeFormat => MySqlGuidFormat.Char36;

        protected override int DescriptionLength => 128;
    }

    private abstract class RelationshipEvolutionContext : DbContext
    {
        protected RelationshipEvolutionContext(
            DbContextOptions options
        ) : base(options) { }

        protected abstract bool IncludesRelationship { get; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<EvolutionCustomer>(entity =>
            {
                entity.ToTable("GuidEvolutionCustomers");
                entity.HasKey(item => item.Id);

                if (!IncludesRelationship)
                {
                    entity.Ignore(item => item.Shipments);
                }
            });

            modelBuilder.Entity<EvolutionShipment>(entity =>
            {
                entity.ToTable("GuidEvolutionShipments");
                entity.HasKey(item => item.Id);

                if (!IncludesRelationship)
                {
                    entity.Ignore(item => item.CustomerId);
                    entity.Ignore(item => item.Customer);

                    return;
                }

                entity
                    .HasOne(item => item.Customer)
                    .WithMany(item => item.Shipments)
                    .HasForeignKey(item => item.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }

    private sealed class RelationshipEvolutionSourceContext : RelationshipEvolutionContext
    {
        public RelationshipEvolutionSourceContext(
            DbContextOptions<RelationshipEvolutionSourceContext> options
        ) : base(options) { }

        protected override bool IncludesRelationship => false;
    }

    private sealed class RelationshipEvolutionTargetContext : RelationshipEvolutionContext
    {
        public RelationshipEvolutionTargetContext(
            DbContextOptions<RelationshipEvolutionTargetContext> options
        ) : base(options) { }

        protected override bool IncludesRelationship => true;
    }

    private abstract class RequiredBackfillContext : DbContext
    {
        protected RequiredBackfillContext(
            DbContextOptions options
        ) : base(options) { }

        protected abstract bool AssigneeRequired { get; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.SharedTypeEntity<Dictionary<string, object>>(
                "GuidAssignee",
                entity =>
                {
                    entity.ToTable("GuidAssignees");
                    entity.IndexerProperty<Guid>("Id");
                    entity.HasKey("Id");
                });

            modelBuilder.SharedTypeEntity<Dictionary<string, object>>(
                "GuidWorkItem",
                entity =>
                {
                    entity.ToTable("GuidWorkItems");
                    entity.IndexerProperty<int>("Id");
                    entity.HasKey("Id");

                    if (AssigneeRequired)
                    {
                        entity.IndexerProperty<Guid>("AssigneeId");
                    }
                    else
                    {
                        entity.IndexerProperty<Guid?>("AssigneeId");
                    }

                    entity
                        .HasOne("GuidAssignee", null)
                        .WithMany()
                        .HasForeignKey("AssigneeId")
                        .OnDelete(DeleteBehavior.Restrict);
                });
        }
    }

    private sealed class RequiredBackfillSourceContext : RequiredBackfillContext
    {
        public RequiredBackfillSourceContext(
            DbContextOptions<RequiredBackfillSourceContext> options
        ) : base(options) { }

        protected override bool AssigneeRequired => false;
    }

    private sealed class RequiredBackfillTargetContext : RequiredBackfillContext
    {
        public RequiredBackfillTargetContext(
            DbContextOptions<RequiredBackfillTargetContext> options
        ) : base(options) { }

        protected override bool AssigneeRequired => true;
    }

    private abstract class BinaryOverrideContext : DbContext
    {
        protected BinaryOverrideContext(
            DbContextOptions options
        ) : base(options) { }

        protected abstract bool IncludesReference { get; }

        protected virtual bool ReferenceRequired => false;

        protected virtual bool HasReferenceDefault => false;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.SharedTypeEntity<Dictionary<string, object>>(
                "BinaryOverrideRecord",
                entity =>
                {
                    entity.ToTable("BinaryOverrideRecords");
                    entity.IndexerProperty<int>("Id");
                    entity.HasKey("Id");

                    if (!IncludesReference)
                    {
                        return;
                    }

                    PropertyBuilder property = ReferenceRequired
                        ? entity.IndexerProperty<Guid>("ReferenceId")
                        : entity.IndexerProperty<Guid?>("ReferenceId");

                    property.HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

                    if (HasReferenceDefault)
                    {
                        property.HasDefaultValue(Guid.Parse(BinaryOverrideDefault));
                    }
                });
        }
    }

    private sealed class BinaryOverrideEmptyContext : BinaryOverrideContext
    {
        public BinaryOverrideEmptyContext(
            DbContextOptions<BinaryOverrideEmptyContext> options
        ) : base(options) { }

        protected override bool IncludesReference => false;
    }

    private sealed class BinaryOverrideNullableContext : BinaryOverrideContext
    {
        public BinaryOverrideNullableContext(
            DbContextOptions<BinaryOverrideNullableContext> options
        ) : base(options) { }

        protected override bool IncludesReference => true;
    }

    private sealed class BinaryOverrideRequiredContext : BinaryOverrideContext
    {
        public BinaryOverrideRequiredContext(
            DbContextOptions<BinaryOverrideRequiredContext> options
        ) : base(options) { }

        protected override bool IncludesReference => true;

        protected override bool ReferenceRequired => true;
    }

    private sealed class BinaryOverrideDefaultedContext : BinaryOverrideContext
    {
        public BinaryOverrideDefaultedContext(
            DbContextOptions<BinaryOverrideDefaultedContext> options
        ) : base(options) { }

        protected override bool IncludesReference => true;

        protected override bool ReferenceRequired => true;

        protected override bool HasReferenceDefault => true;
    }

    private sealed class EvolutionCustomer
    {
        public Guid Id { get; init; }

        public ICollection<EvolutionShipment> Shipments { get; } = [];
    }

    private sealed class EvolutionShipment
    {
        public int Id { get; init; }

        public Guid CustomerId { get; init; }

        public EvolutionCustomer Customer { get; init; } = null!;
    }

    private sealed class FixedMigrationsModelDiffer : IMigrationsModelDiffer
    {
        private readonly MigrationOperation[] _operations;

        public FixedMigrationsModelDiffer(
            params MigrationOperation[] operations
        )
        {
            _operations = operations;
        }

        public bool HasDifferences(
            IRelationalModel? source,
            IRelationalModel? target
        ) => _operations.Length > 0;

        public IReadOnlyList<MigrationOperation> GetDifferences(
            IRelationalModel? source,
            IRelationalModel? target
        ) => _operations;
    }

    private sealed class TextGuidDocument
    {
        public Guid Id { get; init; }

        public ICollection<TextGuidDocumentRevision> Revisions { get; } = [];
    }

    private sealed class TextGuidDocumentRevision
    {
        public int Id { get; init; }

        public Guid DocumentId { get; init; }

        public string Description { get; init; } = string.Empty;

        public TextGuidDocument Document { get; init; } = null!;
    }
}
