namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Dependent entity used by the generated Char36 migration model.
/// </summary>
public sealed class Char36DesignRevision
{
    /// <summary>
    /// Gets or sets the revision key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the principal Guid key.
    /// </summary>
    public Guid DocumentId { get; set; }

    /// <summary>
    /// Gets or sets the principal navigation.
    /// </summary>
    public Char36DesignDocument Document { get; set; } = null!;
}
