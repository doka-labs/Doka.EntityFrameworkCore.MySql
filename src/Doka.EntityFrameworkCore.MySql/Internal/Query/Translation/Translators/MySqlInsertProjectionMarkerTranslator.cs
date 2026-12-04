namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Forces each insert assignment to become an ordinary typed SQL projection, including constants.</summary>
internal sealed class MySqlInsertProjectionMarkerTranslator : IMethodCallTranslator
{
    /// <inheritdoc />
    public SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger
    ) => method.DeclaringType == typeof(MySqlInsertProjectionMarker)
        && method.Name == nameof(MySqlInsertProjectionMarker.Value)
        && arguments.Count == 1
            ? arguments[0]
            : null;
}
