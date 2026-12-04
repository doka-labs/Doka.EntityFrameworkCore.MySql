namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the generated database-default migration model.
/// </summary>
public sealed class DatabaseCollationDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the inherited-collation value.
    /// </summary>
    public string Name { get; set; } = null!;
}
