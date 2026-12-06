using ExpressionExtensions = Microsoft.EntityFrameworkCore.Query.ExpressionExtensions;

namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlSqlTranslatingExpressionVisitor
{
    /// <inheritdoc />
    public override SqlExpression GenerateGreatest(
        IReadOnlyList<SqlExpression> expressions,
        Type resultType
    ) => GenerateComparisonFunction("GREATEST", expressions, resultType);

    /// <inheritdoc />
    public override SqlExpression GenerateLeast(
        IReadOnlyList<SqlExpression> expressions,
        Type resultType
    ) => GenerateComparisonFunction("LEAST", expressions, resultType);

    /// <summary>
    /// Preserves promoted coalesce result mappings, translates <see cref="DateTime" />
    /// subtraction to the provider's tick-valued SQL sentinel, and delegates every
    /// other binary expression to EF Core.
    /// </summary>
    protected override Expression VisitBinary(
        BinaryExpression binaryExpression
    )
    {
        if (binaryExpression.NodeType == ExpressionType.ArrayIndex
            && binaryExpression.Left.Type == typeof(byte[]))
        {
            return TranslateByteArrayElementAccess(
                binaryExpression.Left,
                binaryExpression.Right);
        }

        if (binaryExpression.NodeType is ExpressionType.LeftShift or ExpressionType.RightShift)
        {
            return TranslateShift(binaryExpression);
        }

        if (HasPromotedCoalesceOperand(binaryExpression)
            && TranslatePromotedCoalesce(binaryExpression) is { } coalesce)
        {
            return coalesce;
        }

        if (IsTimeSpanAddition(binaryExpression))
        {
            return TranslateTimeSpanAddition(binaryExpression);
        }

        if (IsDateTimeOffsetSubtraction(binaryExpression))
        {
            return TranslateDateTimeOffsetSubtraction(binaryExpression);
        }

        if (!IsDateTimeDifference(binaryExpression)
            && !IsTimeOnlyDifference(binaryExpression))
        {
            return base.VisitBinary(binaryExpression);
        }

        var left = Visit(binaryExpression.Left);
        var right = Visit(binaryExpression.Right);

        if (left is not SqlExpression leftSql
            || right is not SqlExpression rightSql)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        if (IsTimeOnlyDifference(binaryExpression))
        {
            return _sqlExpressionFactory.Function(
                MySqlSentinelContract.GetName(MySqlSentinelKind.TimeDifferenceTicks),
                [
                    leftSql,
                    rightSql,
                ],
                nullable: true,
                argumentsPropagateNullability: s_twoArgumentNullPropagation,
                typeof(TimeSpan),
                MySqlTimeSpanTicksTypeMapping.Default);
        }

        return _sqlExpressionFactory.Function(
            MySqlSentinelContract.GetName(MySqlSentinelKind.DateTimeDifferenceTicks),
            [
                rightSql,
                leftSql,
            ],
            nullable: true,
            argumentsPropagateNullability: s_twoArgumentNullPropagation,
            binaryExpression.Type,
            MySqlTimeSpanTicksTypeMapping.Default);
    }

    private Expression TranslateTimeSpanAddition(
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
            "ADDTIME",
            [
                _sqlExpressionFactory.ApplyTypeMapping(left, timeSpanMapping),
                _sqlExpressionFactory.ApplyTypeMapping(right, timeSpanMapping),
            ],
            nullable: true,
            argumentsPropagateNullability: s_twoArgumentNullPropagation,
            typeof(TimeSpan),
            timeSpanMapping);
    }

    private Expression TranslateByteArrayElementAccess(
        Expression arrayExpression,
        Expression indexExpression
    )
    {
        if (Visit(arrayExpression) is not SqlExpression array
            || Visit(indexExpression) is not SqlExpression index)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        var element = _sqlExpressionFactory.Function(
            "SUBSTRING",
            [
                array,
                _sqlExpressionFactory.Add(index, _sqlExpressionFactory.Constant(1)),
                _sqlExpressionFactory.Constant(1),
            ],
            nullable: true,
            argumentsPropagateNullability:
            [
                true,
                true,
                false,
            ],
            typeof(byte[]),
            array.TypeMapping);

        return _sqlExpressionFactory.Function(
            "ASCII",
            [element],
            nullable: true,
            argumentsPropagateNullability: s_singleArgumentNullPropagation,
            typeof(byte));
    }

    private Expression TranslateShift(
        BinaryExpression binaryExpression
    )
    {
        if (Visit(binaryExpression.Left) is not SqlExpression left
            || Visit(binaryExpression.Right) is not SqlExpression right)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        return _sqlExpressionFactory.Function(
            MySqlSentinelContract.GetName(
                binaryExpression.NodeType == ExpressionType.LeftShift
                    ? MySqlSentinelKind.LeftShift
                    : MySqlSentinelKind.RightShift),
            [
                left,
                right,
            ],
            nullable: true,
            argumentsPropagateNullability: s_twoArgumentNullPropagation,
            binaryExpression.Type,
            left.TypeMapping);
    }

    private static bool IsSignedIntegralType(
        Type type
    )
    {
        type = type.UnwrapNullableType();

        return type == typeof(sbyte) || type == typeof(short) || type == typeof(int) || type == typeof(long);
    }

    /// <summary>
    /// Preserves the explicit CLR conversion carried by a coalesce expression
    /// instead of letting EF Core infer the result mapping from its left operand.
    /// </summary>
    /// <remarks>
    /// A coalesce such as <c>uint? ?? double</c> stores its numeric promotion in a
    /// conversion around the nullable left operand. The relational base visitor removes
    /// that promotion before creating <c>COALESCE</c>, which would otherwise make the
    /// result reader use the unsigned-integer mapping and truncate fractional values.
    /// </remarks>
    private SqlExpression? TranslatePromotedCoalesce(
        BinaryExpression binaryExpression
    )
    {
        if (Visit(binaryExpression.Left) is not SqlExpression left
            || Visit(binaryExpression.Right) is not SqlExpression right)
        {
            return null;
        }

        var resultType = binaryExpression.Type.UnwrapNullableType();
        var resultTypeMapping = _typeMappingSource.FindMapping(resultType);
        if (resultTypeMapping is null)
        {
            return null;
        }

        var convertedLeft = _sqlExpressionFactory.Convert(left, resultType, resultTypeMapping);
        var convertedRight = right.Type == resultType
            ? _sqlExpressionFactory.ApplyTypeMapping(right, resultTypeMapping)
            : _sqlExpressionFactory.Convert(right, resultType, resultTypeMapping);

        return _sqlExpressionFactory.Coalesce(convertedLeft, convertedRight, resultTypeMapping);
    }

    private static bool HasPromotedCoalesceOperand(
        BinaryExpression binaryExpression
    )
    {
        if (binaryExpression.NodeType != ExpressionType.Coalesce)
        {
            return false;
        }

        var resultType = binaryExpression.Type.UnwrapNullableType();
        var leftSourceType = binaryExpression.Left.Type.UnwrapNullableType();

        if (binaryExpression.Left is UnaryExpression
            {
                NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked,
            } conversion)
        {
            leftSourceType = conversion.Operand.Type.UnwrapNullableType();
        }

        return leftSourceType != resultType;
    }

    private SqlExpression GenerateComparisonFunction(
        string functionName,
        IReadOnlyList<SqlExpression> expressions,
        Type resultType
    )
    {
        var resultTypeMapping = ExpressionExtensions.InferTypeMapping(expressions);

        return _sqlExpressionFactory.Function(
            functionName,
            expressions,
            nullable: true,
            argumentsPropagateNullability: Enumerable.Repeat(true, expressions.Count),
            resultType,
            resultTypeMapping);
    }

    private static bool IsDateTimeDifference(
        BinaryExpression binaryExpression
    ) => binaryExpression.NodeType == ExpressionType.Subtract
        && binaryExpression.Left.Type.UnwrapNullableType() == typeof(DateTime)
        && binaryExpression.Right.Type.UnwrapNullableType() == typeof(DateTime)
        && binaryExpression.Type.UnwrapNullableType() == typeof(TimeSpan);

    private static bool IsTimeOnlyDifference(
        BinaryExpression binaryExpression
    ) => binaryExpression.NodeType == ExpressionType.Subtract
        && binaryExpression.Left.Type.UnwrapNullableType() == typeof(TimeOnly)
        && binaryExpression.Right.Type.UnwrapNullableType() == typeof(TimeOnly)
        && binaryExpression.Type.UnwrapNullableType() == typeof(TimeSpan);

    private static bool IsTimeSpanAddition(
        BinaryExpression binaryExpression
    ) => binaryExpression.NodeType == ExpressionType.Add
        && binaryExpression.Left.Type.UnwrapNullableType() == typeof(TimeSpan)
        && binaryExpression.Right.Type.UnwrapNullableType() == typeof(TimeSpan)
        && binaryExpression.Type.UnwrapNullableType() == typeof(TimeSpan);
}
