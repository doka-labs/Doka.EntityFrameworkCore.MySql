namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for generated relationship models using a context-level Char36 default.
/// </summary>
public sealed class DefaultChar36RelationshipDesignContext : DbContext
{
    /// <summary>
    /// Creates the relationship design context.
    /// </summary>
    public DefaultChar36RelationshipDesignContext(
        DbContextOptions<DefaultChar36RelationshipDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<DefaultChar36RelationshipARoot>(entity => entity.HasKey(item => item.Id));

        modelBuilder.Entity<DefaultChar36RelationshipBLeft>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity
                .HasOne(item => item.Root)
                .WithOne()
                .HasForeignKey<DefaultChar36RelationshipBLeft>(item => item.Id);
        });

        modelBuilder.Entity<DefaultChar36RelationshipCRight>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity
                .HasOne(item => item.Root)
                .WithOne()
                .HasForeignKey<DefaultChar36RelationshipCRight>(item => item.Id);
        });

        modelBuilder.Entity<DefaultChar36RelationshipZLeaf>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity
                .HasOne(item => item.Left)
                .WithMany()
                .HasForeignKey(item => item.ReferenceId);

            entity
                .HasOne(item => item.Right)
                .WithMany()
                .HasForeignKey(item => item.ReferenceId);
        });

        modelBuilder.Entity<DefaultChar36RelationshipZNullableLeaf>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity
                .HasOne(item => item.Left)
                .WithMany()
                .HasForeignKey(item => item.OptionalReferenceId);

            entity
                .HasOne(item => item.Right)
                .WithMany()
                .HasForeignKey(item => item.OptionalReferenceId);
        });
    }
}
