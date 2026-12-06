namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity for the converted-Char36-only namespace regression.
/// </summary>
public sealed class Char36SeedOnlyDesignRecord
{
    /// <summary>
    /// Gets or sets the converted Char36 key.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the seed label.
    /// </summary>
    public string Name { get; set; } = string.Empty;
}
