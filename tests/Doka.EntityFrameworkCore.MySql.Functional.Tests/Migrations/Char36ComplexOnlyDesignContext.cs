namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Design context whose only converted Guid is nested in a complex property.
/// </summary>
public sealed class Char36ComplexOnlyDesignContext : DbContext
{
    /// <summary>
    /// Creates the converted-Char36 complex-property design context.
    /// </summary>
    public Char36ComplexOnlyDesignContext(
        DbContextOptions<Char36ComplexOnlyDesignContext> options
    ) : base(options) { }

    /// <inheritdoc />
    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        modelBuilder.Entity<Char36ComplexOnlyDesignRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.ComplexProperty(
                record => record.Details,
                complex =>
                {
                    complex
                        .Property(details => details.ExternalId)
                        .HasDefaultValue(new Guid("0517e651-62e5-4a93-845d-fd87b14e4363"));

                    complex
                        .Property(details => details.ApplicationId)
                        .HasConversion<string>()
                        .HasColumnType("varchar(36)");
                });
        });
    }
}
