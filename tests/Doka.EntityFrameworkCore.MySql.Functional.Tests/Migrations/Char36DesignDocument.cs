namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Principal entity used by the generated Char36 migration model.
/// </summary>
public sealed class Char36DesignDocument
{
    /// <summary>
    /// Gets or sets the client-generated key.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets the dependent revisions.
    /// </summary>
    public ICollection<Char36DesignRevision> Revisions { get; } = [];
}
