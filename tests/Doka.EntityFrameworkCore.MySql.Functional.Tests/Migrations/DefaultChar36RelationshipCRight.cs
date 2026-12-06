namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Right relationship branch for the generated context-level Char36 model.
/// </summary>
public sealed class DefaultChar36RelationshipCRight
{
    /// <summary>
    /// Gets or sets the shared primary and foreign key.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the root navigation.
    /// </summary>
    public DefaultChar36RelationshipARoot Root { get; set; } = null!;
}
