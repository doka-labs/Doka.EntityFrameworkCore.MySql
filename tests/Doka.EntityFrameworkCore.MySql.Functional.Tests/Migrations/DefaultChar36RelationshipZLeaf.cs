namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Leaf entity whose GUID participates in both relationship branches.
/// </summary>
public sealed class DefaultChar36RelationshipZLeaf
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the GUID shared by both foreign keys.
    /// </summary>
    public Guid ReferenceId { get; set; }

    /// <summary>
    /// Gets or sets the left branch navigation.
    /// </summary>
    public DefaultChar36RelationshipBLeft Left { get; set; } = null!;

    /// <summary>
    /// Gets or sets the right branch navigation.
    /// </summary>
    public DefaultChar36RelationshipCRight Right { get; set; } = null!;
}
