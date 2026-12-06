namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for generated provider-native Char36 migration models.
/// </summary>
public sealed class Char36DesignContext : DbContext
{
    /// <summary>
    /// Creates the test context.
    /// </summary>
    public Char36DesignContext(
        DbContextOptions<Char36DesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<Char36DesignDocument>(entity =>
        {
            entity.ToTable("Char36DesignDocuments");
            entity.HasKey(document => document.Id);
            entity
                .Property(document => document.Id)
                .HasMySqlGuidFormat(MySqlGuidFormat.Char36)
                .UseMySqlClientGuidValueGeneration();
        });

        modelBuilder.Entity<Char36DesignRevision>(entity =>
        {
            entity.ToTable("Char36DesignRevisions");
            entity.HasKey(revision => revision.Id);
            entity
                .Property(revision => revision.DocumentId)
                .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

            entity
                .HasOne(revision => revision.Document)
                .WithMany(document => document.Revisions)
                .HasForeignKey(revision => revision.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
