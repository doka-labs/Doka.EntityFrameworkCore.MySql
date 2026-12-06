namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the provider-owned Guid seed design model.
/// </summary>
public sealed class GuidSeedDesignRecord
{
    /// <summary>
    /// Gets or sets the context-default Char36 key.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets an explicitly configured Char36 value.
    /// </summary>
    public Guid ExplicitChar36 { get; set; }

    /// <summary>
    /// Gets or sets an explicitly configured Binary16 value.
    /// </summary>
    public Guid Binary16 { get; set; }

    /// <summary>
    /// Gets or sets an optional context-default Char36 value.
    /// </summary>
    public Guid? OptionalChar36 { get; set; }

    /// <summary>
    /// Gets or sets a value with a provider-owned Char36 default.
    /// </summary>
    public Guid DefaultChar36 { get; set; }

    /// <summary>
    /// Gets or sets a value with a provider-owned Binary16 default.
    /// </summary>
    public Guid DefaultBinary16 { get; set; }

    /// <summary>
    /// Gets or sets an optional value with a provider-owned Char36 default.
    /// </summary>
    public Guid? OptionalDefaultChar36 { get; set; }

    /// <summary>
    /// Gets or sets a value with an empty provider-owned Char36 default.
    /// </summary>
    public Guid EmptyDefaultChar36 { get; set; }

    /// <summary>
    /// Gets or sets the seed label.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets the dependents using the required foreign key.
    /// </summary>
    public ICollection<GuidSeedDependentRecord> RequiredDependents { get; } = [];

    /// <summary>
    /// Gets the dependents using the optional foreign key.
    /// </summary>
    public ICollection<GuidSeedDependentRecord> OptionalDependents { get; } = [];
}
