namespace Doka.EntityFrameworkCore.MySql.FunctionalTests;

/// <summary>
/// Test context for generated application-time migration models.
/// </summary>
public sealed class ApplicationTimeDesignContext : DbContext
{
    /// <summary>
    /// Creates the test context.
    /// </summary>
    public ApplicationTimeDesignContext(
        DbContextOptions<ApplicationTimeDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<ApplicationTimeDesignRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.ToTable(
                "ApplicationTimeRecords",
                table => table.HasApplicationTimePeriod<ApplicationTimeDesignRecord>(applicationTime =>
                {
                    applicationTime.HasPeriodName("BusinessValidity");
                    applicationTime
                        .HasPeriodStart(record => record.BusinessFrom)
                        .HasColumnName("business_from");

                    applicationTime
                        .HasPeriodEnd(record => record.BusinessTo)
                        .HasColumnName("business_to");
                }));
        });
    }
}
