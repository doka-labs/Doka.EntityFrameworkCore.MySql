namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Base entity for the native enum discriminator design model.
/// </summary>
public abstract class EnumDiscriminatorDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }
}
