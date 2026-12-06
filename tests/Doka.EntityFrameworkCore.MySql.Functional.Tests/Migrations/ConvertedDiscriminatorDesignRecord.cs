namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Base entity for the converted discriminator design model.
/// </summary>
public abstract class ConvertedDiscriminatorDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }
}
