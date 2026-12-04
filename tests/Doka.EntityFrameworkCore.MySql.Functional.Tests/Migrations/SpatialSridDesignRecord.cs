namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the generated spatial SRID migration model.
/// </summary>
public sealed class SpatialSridDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the SRID-constrained location.
    /// </summary>
    public Point Location { get; set; } = null!;
}
