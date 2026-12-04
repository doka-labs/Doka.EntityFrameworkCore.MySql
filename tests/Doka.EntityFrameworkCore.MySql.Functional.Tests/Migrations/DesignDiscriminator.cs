namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Model-side values for the converted discriminator design model.
/// </summary>
public enum DesignDiscriminator
{
    /// <summary>
    /// Identifies the mapped derived type.
    /// </summary>
    [JsonStringEnumMemberName("K")]
    Known,

    /// <summary>
    /// Represents a discriminator value unknown to the model hierarchy.
    /// </summary>
    [EnumMember(Value = "F")]
    Future,
}
