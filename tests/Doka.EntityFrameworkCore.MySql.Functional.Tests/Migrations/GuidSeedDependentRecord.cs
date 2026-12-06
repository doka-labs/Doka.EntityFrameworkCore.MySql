namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Seeded dependent used to verify provider-owned Guid foreign keys.
/// </summary>
public sealed class GuidSeedDependentRecord
{
    /// <summary>
    /// Gets or sets the dependent key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the required provider-owned Char36 foreign key.
    /// </summary>
    public Guid PrincipalId { get; set; }

    /// <summary>
    /// Gets or sets the optional provider-owned Char36 foreign key.
    /// </summary>
    public Guid? OptionalPrincipalId { get; set; }

    /// <summary>
    /// Gets or sets the seed label.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the required principal navigation.
    /// </summary>
    public GuidSeedDesignRecord Principal { get; set; } = null!;

    /// <summary>
    /// Gets or sets the optional principal navigation.
    /// </summary>
    public GuidSeedDesignRecord? OptionalPrincipal { get; set; }
}
