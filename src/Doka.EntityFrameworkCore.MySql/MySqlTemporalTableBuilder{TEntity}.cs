using Doka.EntityFrameworkCore.MySql.Internal.Metadata;

namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Configures a temporal table mapping for a typed entity.
/// </summary>
/// <typeparam name="TEntity">The entity CLR type.</typeparam>
public sealed class
    MySqlTemporalTableBuilder<
        [DynamicallyAccessedMembers(MySqlTrimmingConstants.EntityType)] TEntity> : MySqlTemporalTableBuilder
    where TEntity : class
{
    internal MySqlTemporalTableBuilder(
        EntityTypeBuilder<TEntity> entityTypeBuilder
    ) : base(entityTypeBuilder) { }
}
