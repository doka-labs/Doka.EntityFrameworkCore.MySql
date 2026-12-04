namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Entity for the converted-Char36 complex-property namespace regression.
/// </summary>
public sealed class Char36ComplexOnlyDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the complex details.
    /// </summary>
    public Char36ComplexOnlyDesignDetails Details { get; set; } = new();
}
