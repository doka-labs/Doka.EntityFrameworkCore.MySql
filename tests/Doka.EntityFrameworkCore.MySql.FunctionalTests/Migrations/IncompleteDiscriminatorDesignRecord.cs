namespace Doka.EntityFrameworkCore.MySql.FunctionalTests;

/// <summary>
/// Base entity for the incomplete discriminator design model.
/// </summary>
public abstract class IncompleteDiscriminatorDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }
}
