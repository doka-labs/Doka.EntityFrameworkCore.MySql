namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Preserves an exact ROWS or numeric RANGE frame in the SQL tree and quotation.</summary>
internal sealed record MySqlWindowFrame(
    bool Rows,
    MySqlWindowBoundKind StartKind,
    SqlExpression? StartOffset,
    MySqlWindowBoundKind EndKind,
    SqlExpression? EndOffset
)
{
    private static readonly ConstructorInfo s_constructor = typeof(MySqlWindowFrame).GetConstructor(
    [
        typeof(bool),
        typeof(MySqlWindowBoundKind),
        typeof(SqlExpression),
        typeof(MySqlWindowBoundKind),
        typeof(SqlExpression),
    ])!;

    /// <summary>Visits actual parameterized offsets without evaluating or capturing them.</summary>
    public MySqlWindowFrame Visit(
        ExpressionVisitor visitor
    )
    {
        var start = (SqlExpression?)visitor.Visit(StartOffset);
        var end = (SqlExpression?)visitor.Visit(EndOffset);

        return ReferenceEquals(start, StartOffset) && ReferenceEquals(end, EndOffset)
            ? this
            : this with
            {
                StartOffset = start,
                EndOffset = end,
            };
    }

    /// <summary>Reconstructs all frame facets without embedding an opaque runtime descriptor constant.</summary>
    [Experimental("EF9100")]
    public Expression Quote() => Expression.New(
        s_constructor,
        Expression.Constant(Rows),
        Expression.Constant(StartKind),
        StartOffset?.Quote() ?? Expression.Constant(null, typeof(SqlExpression)),
        Expression.Constant(EndKind),
        EndOffset?.Quote() ?? Expression.Constant(null, typeof(SqlExpression)));
}
