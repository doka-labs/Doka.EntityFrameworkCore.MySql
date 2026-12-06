namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity used by the generated application-time migration model.
/// </summary>
public sealed class ApplicationTimeDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the inclusive application-time boundary.
    /// </summary>
    public DateTime BusinessFrom { get; set; }

    /// <summary>
    /// Gets or sets the exclusive application-time boundary.
    /// </summary>
    public DateTime BusinessTo { get; set; }
}
