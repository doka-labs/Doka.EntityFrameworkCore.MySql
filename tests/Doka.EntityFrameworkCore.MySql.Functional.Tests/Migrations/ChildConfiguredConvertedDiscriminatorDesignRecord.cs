namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Base entity whose converted discriminator value is configured from a derived entity builder.
/// </summary>
public abstract class ChildConfiguredConvertedDiscriminatorDesignRecord
{
    /// <summary>
    /// Gets or sets the key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the discriminator value stored through an application converter.
    /// </summary>
    public DesignDiscriminator Discriminator { get; set; }
}
