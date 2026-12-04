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

    private SqlExpression? TranslateDateTimeOffsetOffset(
        SqlExpression offset
    )
    {
        var timeSpanMapping = _typeMappingSource.FindMapping(typeof(TimeSpan))!;

        return offset switch
        {
            SqlConstantExpression { Value: TimeSpan value } => _sqlExpressionFactory.Constant(
                ValidateDateTimeOffset(value),
                timeSpanMapping),
            SqlParameterExpression parameter => CreateDateTimeOffsetRuntimeParameter(parameter, timeSpanMapping),
            _ => null,
        };
    }

    private SqlParameterExpression CreateDateTimeOffsetRuntimeParameter(
        SqlParameterExpression parameter,
        RelationalTypeMapping timeSpanMapping
    )
    {
        var lambda = Expression.Lambda<Func<QueryContext, TimeSpan>>(
            Expression.Call(
                s_validateDateTimeOffsetParameterMethod,
                QueryCompilationContext.QueryContextParameter,
                Expression.Constant(parameter.Name)),
            QueryCompilationContext.QueryContextParameter);

        var runtimeParameter = _queryCompilationContext.RegisterRuntimeParameter(
            $"{parameter.Name}_datetimeoffset",
            lambda);

        return new SqlParameterExpression(runtimeParameter.Name, runtimeParameter.Type, timeSpanMapping);
    }

    private static TimeSpan ValidateDateTimeOffsetParameter(
        QueryContext queryContext,
        string parameterName
    ) => queryContext.Parameters.TryGetValue(parameterName, out var value)
        && value is TimeSpan offset
            ? ValidateDateTimeOffset(offset)
            : throw new InvalidOperationException(
                $"DateTimeOffset offset parameter '{parameterName}' does not contain a TimeSpan value.");

    private static TimeSpan ValidateDateTimeOffset(
        TimeSpan offset
    )
    {
        if (offset.Ticks % TimeSpan.TicksPerMinute != 0)
        {
            throw new InvalidOperationException("A DateTimeOffset offset must be specified in whole minutes.");
        }

        if (offset < TimeSpan.FromHours(-14)
            || offset > TimeSpan.FromHours(14))
        {
            throw new InvalidOperationException("A DateTimeOffset offset must be between -14:00 and +14:00.");
        }

        return offset;
    }

    private static bool IsDateTimeOffsetSubtraction(
        BinaryExpression binaryExpression
    ) => binaryExpression.NodeType == ExpressionType.Subtract
        && binaryExpression.Left.Type.UnwrapNullableType() == typeof(DateTimeOffset)
        && binaryExpression.Right.Type.UnwrapNullableType() == typeof(TimeSpan)
        && binaryExpression.Type.UnwrapNullableType() == typeof(DateTimeOffset);
}
