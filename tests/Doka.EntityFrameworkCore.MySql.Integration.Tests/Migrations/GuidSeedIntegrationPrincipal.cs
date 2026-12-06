namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class GuidSeedIntegrationPrincipal
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the binary16.
    /// </summary>
    public Guid Binary16 { get; set; }

    /// <summary>
    /// Gets or sets the optional char36.
    /// </summary>
    public Guid? OptionalChar36 { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets the required dependents.
    /// </summary>
    public ICollection<GuidSeedIntegrationDependent> RequiredDependents { get; } = [];

    /// <summary>
    /// Gets the optional dependents.
    /// </summary>
    public ICollection<GuidSeedIntegrationDependent> OptionalDependents { get; } = [];
}
