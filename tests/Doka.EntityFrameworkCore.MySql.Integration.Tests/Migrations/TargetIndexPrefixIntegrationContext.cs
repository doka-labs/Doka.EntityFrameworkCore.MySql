namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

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
