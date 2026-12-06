namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlGuidMigrationIntegrationTests
{
    private abstract class GuidStorageContext : DbContext
    {
        protected GuidStorageContext(
            DbContextOptions options
        ) : base(options) { }

        /// <summary>
        /// Verifies set.
        /// </summary>
        public DbSet<GuidStorageRecord> Records => Set<GuidStorageRecord>();

        protected abstract MySqlGuidFormat GuidFormat { get; }

        /// <inheritdoc />
        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<GuidStorageRecord>(entity =>
            {
                entity.ToTable(StorageTransitionTable);
                entity.HasKey(record => record.Id);
                entity
                    .Property(record => record.Id)
                    .UseMySqlAutoIncrementColumn();

                entity
                    .Property(record => record.RequiredValue)
                    .HasMySqlGuidFormat(GuidFormat);

                entity
                    .Property(record => record.OptionalValue)
                    .HasMySqlGuidFormat(GuidFormat);
            });
        }
    }

    private sealed class Char36StorageContext
        : GuidStorageContext
    {
        public Char36StorageContext(
            DbContextOptions<Char36StorageContext> options
        ) : base(options) { }

        /// <inheritdoc />
        protected override MySqlGuidFormat GuidFormat => MySqlGuidFormat.Char36;
    }

    private sealed class Binary16StorageContext
        : GuidStorageContext
    {
        public Binary16StorageContext(
            DbContextOptions<Binary16StorageContext> options
        ) : base(options) { }

        /// <inheritdoc />
        protected override MySqlGuidFormat GuidFormat => MySqlGuidFormat.Binary16;
    }

    private sealed class GuidStorageRecord
    {
        /// <summary>
        /// Gets or sets the id.
        /// </summary>
        public int Id { get; init; }

        /// <summary>
        /// Gets or sets the required value.
        /// </summary>
        public Guid RequiredValue { get; init; }

        /// <summary>
        /// Gets or sets the optional value.
        /// </summary>
        public Guid? OptionalValue { get; init; }
    }

    private sealed class EmptyGuidContext : DbContext
    {
        public EmptyGuidContext(
            DbContextOptions<EmptyGuidContext> options
        ) : base(options) { }
    }

    private abstract class GuidMigrationContext : DbContext
    {
        protected GuidMigrationContext(
            DbContextOptions options
        ) : base(options) { }

        /// <summary>
        /// Verifies set.
        /// </summary>
        public DbSet<TextGuidDocument> Documents => Set<TextGuidDocument>();

        protected abstract bool UseNativeChar36 { get; }

        /// <inheritdoc />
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
            if (UseNativeChar36)
            {
                property.HasMySqlGuidFormat(MySqlGuidFormat.Char36);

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

        /// <inheritdoc />
        protected override bool UseNativeChar36 => false;
    }

    private sealed class NativeChar36GuidContext
        : GuidMigrationContext
    {
        public NativeChar36GuidContext(
            DbContextOptions<NativeChar36GuidContext> options
        ) : base(options) { }

        /// <inheritdoc />
        protected override bool UseNativeChar36 => true;
    }

    private sealed class TextGuidDocument
    {
        /// <summary>
        /// Gets or sets the id.
        /// </summary>
        public Guid Id { get; init; }

        /// <summary>
        /// Gets or sets the revisions.
        /// </summary>
        public ICollection<TextGuidDocumentRevision> Revisions { get; init; } = [];
    }

    private sealed class TextGuidDocumentRevision
    {
        /// <summary>
        /// Gets or sets the id.
        /// </summary>
        public int Id { get; init; }

        /// <summary>
        /// Gets or sets the document id.
        /// </summary>
        public Guid DocumentId { get; init; }

        /// <summary>
        /// Gets or sets the document.
        /// </summary>
        public TextGuidDocument Document { get; init; } = null!;
    }
}
