namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the mixed Guid design model.
/// </summary>
public sealed class MixedGuidDesignRecord
{
    /// <summary>
    /// Gets or sets the Char36 default key.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the explicitly Binary16 value.
    /// </summary>
    public Guid BinaryReference { get; set; }

    /// <summary>
    /// Gets or sets the indexed text value.
    /// </summary>
    public string Name { get; set; } = string.Empty;
}
