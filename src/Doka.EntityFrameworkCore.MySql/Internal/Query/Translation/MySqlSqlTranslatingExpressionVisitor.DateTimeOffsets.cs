namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlSqlTranslatingExpressionVisitor
{
    private Expression TranslateDateTimeOffsetSubtraction(
        BinaryExpression binaryExpression
    )
    {
        if (Visit(binaryExpression.Left) is not SqlExpression left
            || Visit(binaryExpression.Right) is not SqlExpression right)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        var timeSpanMapping = _typeMappingSource.FindMapping(typeof(TimeSpan))!;

        return _sqlExpressionFactory.Function(
            MySqlSentinelContract.GetName(MySqlSentinelKind.DateTimeOffsetSubtractTimeSpan),
            [
                left,
                _sqlExpressionFactory.ApplyTypeMapping(right, timeSpanMapping),
            ],
            nullable: true,
            argumentsPropagateNullability: s_twoArgumentNullPropagation,
            typeof(DateTimeOffset),
            left.TypeMapping);
    }

    private static bool IsDateTimeOffsetSubtraction(
        BinaryExpression binaryExpression
    ) => binaryExpression.NodeType == ExpressionType.Subtract
        && binaryExpression.Left.Type.UnwrapNullableType() == typeof(DateTimeOffset)
        && binaryExpression.Right.Type.UnwrapNullableType() == typeof(TimeSpan)
        && binaryExpression.Type.UnwrapNullableType() == typeof(DateTimeOffset);
}
