using Doka.EntityFrameworkCore.MySql.Internal.Metadata;

namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Configures an application-time period for a typed entity.
/// </summary>
/// <typeparam name="TEntity">The entity type being configured.</typeparam>
public sealed class MySqlApplicationTimeTableBuilder<
    [DynamicallyAccessedMembers(MySqlTrimmingConstants.EntityType)] TEntity> : MySqlApplicationTimeTableBuilder
    where TEntity : class
{
    private readonly EntityTypeBuilder<TEntity> _entityTypeBuilder;

    internal MySqlApplicationTimeTableBuilder(
        EntityTypeBuilder<TEntity> entityTypeBuilder
    ) : base(entityTypeBuilder)
    {
        _entityTypeBuilder = entityTypeBuilder;
    }

    /// <summary>
    /// Configures a non-nullable CLR property as the period start.
    /// </summary>
    /// <param name="propertyExpression">An expression selecting the period-start property.</param>
    /// <returns>A property builder for configuring the period column.</returns>
    public PropertyBuilder<DateTime> HasPeriodStart(
        Expression<Func<TEntity, DateTime>> propertyExpression
    )
    {
        ArgumentNullException.ThrowIfNull(propertyExpression);

        var propertyBuilder = _entityTypeBuilder.Property(propertyExpression);
        _entityTypeBuilder.Metadata.SetMySqlApplicationTimePeriodStartPropertyName(propertyBuilder.Metadata.Name);

        return propertyBuilder.ValueGeneratedNever();
    }

    /// <summary>
    /// Configures a non-nullable CLR property as the period end.
    /// </summary>
    /// <param name="propertyExpression">An expression selecting the period-end property.</param>
    /// <returns>A property builder for configuring the period column.</returns>
    public PropertyBuilder<DateTime> HasPeriodEnd(
        Expression<Func<TEntity, DateTime>> propertyExpression
    )
    {
        ArgumentNullException.ThrowIfNull(propertyExpression);

        var propertyBuilder = _entityTypeBuilder.Property(propertyExpression);
        _entityTypeBuilder.Metadata.SetMySqlApplicationTimePeriodEndPropertyName(propertyBuilder.Metadata.Name);

        return propertyBuilder.ValueGeneratedNever();
    }
}
