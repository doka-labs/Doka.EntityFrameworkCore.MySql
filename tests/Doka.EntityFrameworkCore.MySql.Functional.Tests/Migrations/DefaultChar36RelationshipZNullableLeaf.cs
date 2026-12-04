namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Optional leaf entity whose nullable GUID participates in both relationship branches.
/// </summary>
public sealed class DefaultChar36RelationshipZNullableLeaf
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the optional GUID shared by both foreign keys.
    /// </summary>
    public Guid? OptionalReferenceId { get; set; }

    /// <summary>
    /// Gets or sets the optional left branch navigation.
    /// </summary>
    public DefaultChar36RelationshipBLeft? Left { get; set; }

    /// <summary>
    /// Gets or sets the optional right branch navigation.
    /// </summary>
    public DefaultChar36RelationshipCRight? Right { get; set; }
}
