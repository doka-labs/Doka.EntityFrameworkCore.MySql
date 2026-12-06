namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the generated entity-splitting migration model.
/// </summary>
public sealed class EntitySplitDesignRecord
{
    /// <summary>
    /// Gets or sets the generated key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the property held by the principal table.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the property held by the secondary table.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}
