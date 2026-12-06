namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the application-owned Guid converter seed model.
/// </summary>
public sealed class ApplicationGuidSeedDesignRecord
{
    /// <summary>
    /// Gets or sets the application-converted key.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the seed label.
    /// </summary>
    public string Name { get; set; } = string.Empty;
}
