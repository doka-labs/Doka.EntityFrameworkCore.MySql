namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Test context for generated entity-splitting migration models.
/// </summary>
public sealed class EntitySplitDesignContext : DbContext
{
    /// <summary>
    /// Creates the entity-splitting design context.
    /// </summary>
    public EntitySplitDesignContext(
        DbContextOptions<EntitySplitDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<EntitySplitDesignRecord>(entity =>
        {
            entity.ToTable("EntitySplitDesignRecords");
            entity.HasKey(record => record.Id);
            entity
                .Property(record => record.Id)
                .UseMySqlAutoIncrementColumn();

            entity.SplitToTable(
                "EntitySplitDesignDetails",
                split => split.Property(record => record.Description));
        });
    }
}
