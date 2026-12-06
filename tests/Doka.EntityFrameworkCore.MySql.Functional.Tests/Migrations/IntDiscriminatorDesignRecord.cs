namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Base entity for the native integer discriminator design model.
/// </summary>
public abstract class IntDiscriminatorDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }
}
