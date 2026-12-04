using Doka.EntityFrameworkCore.MySql.Internal.Metadata;

namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Configures a temporal table mapping for a typed owned entity type.
/// </summary>
/// <typeparam name="TOwnerEntity">The owner CLR type.</typeparam>
/// <typeparam name="TDependentEntity">The owned CLR type.</typeparam>
public sealed class MySqlOwnedNavigationTemporalTableBuilder<
    [DynamicallyAccessedMembers(MySqlTrimmingConstants.EntityType)] TOwnerEntity,
    [DynamicallyAccessedMembers(MySqlTrimmingConstants.EntityType)] TDependentEntity> :
    MySqlOwnedNavigationTemporalTableBuilder
    where TOwnerEntity : class
    where TDependentEntity : class
{
    internal MySqlOwnedNavigationTemporalTableBuilder(
        OwnedNavigationBuilder<TOwnerEntity, TDependentEntity> ownedNavigationBuilder
    ) : base(ownedNavigationBuilder) { }
}
