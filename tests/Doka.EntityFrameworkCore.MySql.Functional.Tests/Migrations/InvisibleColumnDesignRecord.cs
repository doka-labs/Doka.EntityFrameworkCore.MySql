namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the generated invisible-column migration model.
/// </summary>
public sealed class InvisibleColumnDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the hidden value.
    /// </summary>
    public string HiddenValue { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the explicitly visible value.
    /// </summary>
    public string VisibleValue { get; set; } = string.Empty;
}
