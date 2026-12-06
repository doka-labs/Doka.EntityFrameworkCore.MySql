namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Complex details containing the only converted Guid in the model.
/// </summary>
public sealed class Char36ComplexOnlyDesignDetails
{
    /// <summary>
    /// Gets or sets the converted identifier.
    /// </summary>
    public Guid ExternalId { get; set; }

    /// <summary>
    /// Gets or sets an application-converted negative control.
    /// </summary>
    public Guid ApplicationId { get; set; }
}
