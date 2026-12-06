namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlSqlTranslatingExpressionVisitor
{
    /// <summary>
    /// Translates non-aggregate <see cref="string.Join(string?, string?[])" /> calls
    /// whose inline array contains columns or parameters. EF Core cannot represent
    /// such an array as a scalar SQL value, so each element is translated separately.
    /// </summary>
    protected override Expression VisitMethodCall(
        MethodCallExpression methodCallExpression
    )
    {
        if (TryTranslateWindow(methodCallExpression, out var window))
        {
            return window!;
        }

        if (methodCallExpression.Method == s_dateTimeOffsetToOffsetMethod
            && methodCallExpression.Object is { } instanceExpression
            && Visit(instanceExpression) is SqlExpression instance
            && Visit(methodCallExpression.Arguments[0]) is SqlExpression translatedOffset
            && TranslateDateTimeOffsetOffset(translatedOffset) is { } offset)
        {
            return _sqlExpressionFactory.Function(
                MySqlSentinelContract.GetName(MySqlSentinelKind.DateTimeOffsetToOffset),
                [
                    instance,
                    offset,
                ],
                nullable: true,
                argumentsPropagateNullability: s_twoArgumentNullPropagation,
                typeof(DateTimeOffset),
                instance.TypeMapping);
        }

        if (methodCallExpression.Method == s_jsonPathExistsMethod)
        {
            return TranslateJsonPathExists(methodCallExpression);
        }

        if (methodCallExpression.Method == s_jsonArrayMethod)
        {
            return TranslateJsonConstruction(methodCallExpression, "JSON_ARRAY", requirePairs: false);
        }

        if (methodCallExpression.Method == s_jsonObjectMethod)
        {
            return TranslateJsonConstruction(methodCallExpression, "JSON_OBJECT", requirePairs: true);
        }

        if (methodCallExpression.Method.IsGenericMethod
            && methodCallExpression.Method.GetGenericMethodDefinition() == s_enumerableContainsMethod
            && TryTranslateConvertedEnumCollectionContains(methodCallExpression) is { } enumCollectionContains)
        {
            return enumCollectionContains;
        }

        if (methodCallExpression.Method.IsGenericMethod
            && methodCallExpression.Method.GetGenericMethodDefinition() == s_enumerableElementAtMethod
            && methodCallExpression.Arguments[0].Type == typeof(byte[]))
        {
            return TranslateByteArrayElementAccess(
                methodCallExpression.Arguments[0],
                methodCallExpression.Arguments[1]);
        }

        if (methodCallExpression.Method == s_convertObjectToStringMethod
            && methodCallExpression.Arguments[0] is UnaryExpression
            {
                NodeType: ExpressionType.Convert, Type: { } type,
            } conversion
            && type == typeof(object))
        {
            // WHY: Unboxing alone retains the operand's CLR type and converter,
            // which cannot shape a string projection. Reuse scalar/enum ToString
            // translation and preserve Convert.ToString(null)'s empty result.
            var translated = Visit(Expression.Call(conversion.Operand, s_objectToStringMethod));

            return translated is SqlExpression sqlExpression
                ? _sqlExpressionFactory.Coalesce(sqlExpression, _sqlExpressionFactory.Constant(string.Empty))
                : translated;
        }

        if (methodCallExpression.Method != s_stringJoinArrayMethod
            || methodCallExpression.Arguments[1] is not NewArrayExpression newArray)
        {
            return base.VisitMethodCall(methodCallExpression);
        }

        return TranslateStringJoin(methodCallExpression.Arguments[0], newArray);
    }

    /// <summary>Translates string.Join over an inline array as CONCAT_WS, where a null element counts as empty text.</summary>
    private Expression TranslateStringJoin(
        Expression separatorExpression,
        NewArrayExpression newArray
    )
    {
        if (Visit(separatorExpression) is not SqlExpression separator)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        var arguments = new List<SqlExpression>(newArray.Expressions.Count + 1)
        {
            separator,
        };

        foreach (var element in newArray.Expressions)
        {
            if (Visit(element) is not SqlExpression translatedElement)
            {
                return QueryCompilationContext.NotTranslatedExpression;
            }

            arguments.Add(
                _sqlExpressionFactory.Coalesce(translatedElement, _sqlExpressionFactory.Constant(string.Empty)));
        }

        var nullPropagation = new bool[arguments.Count];
        nullPropagation[0] = true;

        return _sqlExpressionFactory.Function(
            "CONCAT_WS",
            arguments,
            nullable: true,
            argumentsPropagateNullability: nullPropagation,
            typeof(string),
            _typeMappingSource.FindMapping(typeof(string)));
    }

    private Expression TranslateJsonPathExists(
        MethodCallExpression methodCallExpression
    )
    {
        if (Translate(methodCallExpression.Arguments[2]) is not { } translatedPath)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

#pragma warning disable EF1001 // TranslateProjection is required for EF-owned JSON structural shapers.
        var translatedJson = TranslateProjection(methodCallExpression.Arguments[1]) switch
        {
            SqlExpression scalar => scalar,
            RelationalStructuralTypeShaperExpression
            {
                ValueBufferExpression: JsonQueryExpression { JsonColumn: var jsonColumn },
            } => jsonColumn,
            _ => null,
        };
#pragma warning restore EF1001

        if (translatedJson is null)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        var result = _sqlExpressionFactory.Function(
            "JSON_CONTAINS_PATH",
            [
                translatedJson,
                _sqlExpressionFactory.Constant("one"),
                translatedPath,
            ],
            nullable: true,
            argumentsPropagateNullability: s_threeArgumentNullPropagation,
            typeof(int),
            _typeMappingSource.FindMapping(typeof(int)));

        return _sqlExpressionFactory.Equal(
            result,
            _sqlExpressionFactory.Constant(1));
    }

    private SqlExpression TranslateJsonConstruction(
        MethodCallExpression methodCallExpression,
        string functionName,
        bool requirePairs
    )
    {
        if (methodCallExpression.Arguments[1] is ConstantExpression { Value: object[] { Length: 0 } })
        {
            return _sqlExpressionFactory.Function(
                functionName,
                [],
                nullable: false,
                argumentsPropagateNullability: [],
                typeof(string),
                _typeMappingSource.FindMapping(typeof(string)));
        }

        if (methodCallExpression.Arguments[1] is not NewArrayExpression
            {
                NodeType: ExpressionType.NewArrayInit,
            } values)
        {
            throw new InvalidOperationException(
                $"{methodCallExpression.Method.Name} requires inline params arguments so every JSON value can be "
                + "translated and parameterized by the database provider.");
        }

        if (requirePairs && values.Expressions.Count % 2 != 0)
        {
            throw new InvalidOperationException(
                $"{methodCallExpression.Method.Name} requires an even number of key and value arguments.");
        }

        var arguments = new List<SqlExpression>(values.Expressions.Count);
        var nullTypeMapping = _typeMappingSource.FindMapping(typeof(string))!;

        for (var index = 0; index < values.Expressions.Count; index++)
        {
            var value = UnwrapObjectConversion(values.Expressions[index]);

            if (Visit(value) is not SqlExpression translatedValue)
            {
                throw new InvalidOperationException(
                    $"{methodCallExpression.Method.Name} argument {index + 1} cannot be translated to SQL. "
                    + "Use a database column, a scalar constant, or a parameterized scalar value.");
            }

            arguments.Add(
                translatedValue is SqlConstantExpression { Value: null, TypeMapping: null }
                    ? _sqlExpressionFactory.ApplyTypeMapping(translatedValue, nullTypeMapping)
                    : _sqlExpressionFactory.ApplyDefaultTypeMapping(translatedValue));
        }

        return _sqlExpressionFactory.Function(
            functionName,
            arguments,
            nullable: false,
            argumentsPropagateNullability: new bool[arguments.Count],
            typeof(string),
            _typeMappingSource.FindMapping(typeof(string)));
    }

    private static Expression UnwrapObjectConversion(
        Expression expression
    ) => expression is UnaryExpression
        {
            NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked, Type: { } type,
        } conversion
        && type == typeof(object)
            ? conversion.Operand
            : expression;

    /// <summary>
    /// Translates <c>Contains</c> over enum collections serialized by a value
    /// converter as comma-separated names.
    /// </summary>
    /// <remarks>
    /// Both supported engine families expose <c>FIND_IN_SET</c> for exact
    /// membership in comma-separated strings. Sources:
    /// <see href="https://dev.mysql.com/doc/refman/8.4/en/string-functions.html">
    /// MySQL 8.4 string functions</see> and
    /// <see href="https://mariadb.com/docs/server/reference/sql-functions/string-functions/find_in_set">
    /// MariaDB FIND_IN_SET</see>.
    /// </remarks>
    private SqlExpression? TryTranslateConvertedEnumCollectionContains(
        MethodCallExpression methodCallExpression
    )
    {
        var enumType = methodCallExpression
            .Method
            .GetGenericArguments()[0];

        if (!enumType.IsEnum
            || Visit(methodCallExpression.Arguments[0]) is not SqlExpression collection
            || collection.TypeMapping?.Converter?.ProviderClrType != typeof(string)
            || Visit(methodCallExpression.Arguments[1]) is not SqlExpression item)
        {
            return null;
        }

        var stringMapping = _typeMappingSource.FindMapping(typeof(string))!;
        var itemName = item switch
        {
            SqlConstantExpression { Value: Enum value } => _sqlExpressionFactory.Constant(
                value.ToString(),
                stringMapping),
            SqlParameterExpression parameter => CreateEnumNameRuntimeParameter(parameter, stringMapping),
            _ => null,
        };

        if (itemName is null)
        {
            return null;
        }

        var intMapping = _typeMappingSource.FindMapping(typeof(int))!;
        var position = _sqlExpressionFactory.Function(
            "FIND_IN_SET",
            [
                itemName,
                collection,
            ],
            nullable: true,
            argumentsPropagateNullability: s_twoArgumentNullPropagation,
            typeof(int),
            intMapping);

        return _sqlExpressionFactory.GreaterThan(position, _sqlExpressionFactory.Constant(0, intMapping));
    }

    private SqlParameterExpression CreateEnumNameRuntimeParameter(
        SqlParameterExpression parameter,
        RelationalTypeMapping stringMapping
    )
    {
        var lambda = Expression.Lambda<Func<QueryContext, string?>>(
            Expression.Call(
                s_convertEnumParameterToStringMethod,
                QueryCompilationContext.QueryContextParameter,
                Expression.Constant(parameter.Name)),
            QueryCompilationContext.QueryContextParameter);

        var runtimeParameter = _queryCompilationContext.RegisterRuntimeParameter($"{parameter.Name}_enum_name", lambda);

        return new SqlParameterExpression(runtimeParameter.Name, runtimeParameter.Type, stringMapping);
    }

    private static string? ConvertEnumParameterToString(
        QueryContext queryContext,
        string parameterName
    ) => queryContext.Parameters.TryGetValue(parameterName, out var value)
        ? value?.ToString()
        : null;
}
