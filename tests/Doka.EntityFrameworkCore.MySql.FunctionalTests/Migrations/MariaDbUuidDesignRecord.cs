namespace Doka.EntityFrameworkCore.MySql.FunctionalTests;

/// <summary>
/// Seeded entity used to verify native UUID design-time model values.
/// </summary>
public sealed class MariaDbUuidDesignRecord
{
    /// <summary>
    /// Gets or sets the native UUID key.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets an optional native UUID value.
    /// </summary>
    public Guid? OptionalId { get; set; }
}
