namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class SpatialSeedIntegrationRecord
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the location.
    /// </summary>
    public Point Location { get; set; } = null!;
}
