namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class GuidSeedIntegrationDependent
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the principal id.
    /// </summary>
    public Guid PrincipalId { get; set; }

    /// <summary>
    /// Gets or sets the optional principal id.
    /// </summary>
    public Guid? OptionalPrincipalId { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the principal.
    /// </summary>
    public GuidSeedIntegrationPrincipal Principal { get; set; } = null!;

    /// <summary>
    /// Gets or sets the optional principal.
    /// </summary>
    public GuidSeedIntegrationPrincipal? OptionalPrincipal { get; set; }
}
