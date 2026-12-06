namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Base entity for the complete discriminator design model.
/// </summary>
public abstract class CompleteDiscriminatorDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }
}
