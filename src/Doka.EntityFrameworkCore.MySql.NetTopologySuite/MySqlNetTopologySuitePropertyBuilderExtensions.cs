namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Adds the approved spatial property metadata extensions for the optional NetTopologySuite package.
/// </summary>
public static class MySqlNetTopologySuitePropertyBuilderExtensions
{
    /// <summary>
    /// Configures the fixed SRID contract for a spatial property.
    /// </summary>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="srid">The SRID the spatial mapping expects; it must not be negative.</param>
    /// <returns>The same <see cref="PropertyBuilder" /> instance.</returns>
    public static PropertyBuilder HasSrid(
        this PropertyBuilder propertyBuilder,
        int srid
    )
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ArgumentOutOfRangeException.ThrowIfNegative(srid);

        if (!typeof(Geometry).IsAssignableFrom(propertyBuilder.Metadata.ClrType))
        {
            throw new InvalidOperationException(
                $"The property '{propertyBuilder.Metadata.DeclaringType.DisplayName()}.{propertyBuilder.Metadata.Name}' is not a NetTopologySuite geometry property.");
        }

        propertyBuilder.Metadata.SetMySqlSpatialReferenceSystemId(srid);

        return propertyBuilder;
    }

    /// <summary>
    /// Configures the fixed SRID contract for a typed spatial property.
    /// </summary>
    /// <typeparam name="TGeometry">The geometry type of the property.</typeparam>
    /// <param name="propertyBuilder">The property builder.</param>
    /// <param name="srid">The SRID the spatial mapping expects; it must not be negative.</param>
    /// <returns>The same <see cref="PropertyBuilder{TProperty}" /> instance.</returns>
    public static PropertyBuilder<TGeometry> HasSrid<TGeometry>(
        this PropertyBuilder<TGeometry> propertyBuilder,
        int srid
    )
        where TGeometry : Geometry
    {
        ArgumentNullException.ThrowIfNull(propertyBuilder);

        ((PropertyBuilder)propertyBuilder).HasSrid(srid);

        return propertyBuilder;
    }
}
