namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

internal sealed class TargetIndexPrefixIntegrationContext : DbContext
{
    /// <summary>
    /// Initializes the TargetIndexPrefixIntegrationContext fixture.
    /// </summary>
    public TargetIndexPrefixIntegrationContext(
        DbContextOptions<TargetIndexPrefixIntegrationContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    ) => SourceIndexPrefixIntegrationContext.ConfigureIndex(modelBuilder, 48);
}
