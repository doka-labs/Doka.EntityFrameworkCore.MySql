namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMethodCallTranslator
{
    /// <summary>Translates string predicates such as Contains, StartsWith and Equals; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateStringPredicate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        if (method == s_stringIsNullOrEmptyMethod)
        {
            return TranslateStringIsNullOrEmpty(arguments[0]);
        }

        if (method == s_stringContainsMethod
            && instance is not null)
        {
            return TranslateContains(instance, arguments[0]);
        }

        if (method == s_stringStartsWithMethod
            && instance is not null)
        {
            return TranslateStartsWith(instance, arguments[0]);
        }

        if (method == s_stringEndsWithMethod
            && instance is not null)
        {
            return TranslateEndsWith(instance, arguments[0]);
        }

        if (method == s_stringEqualsInstanceMethod
            && instance is not null)
        {
            return _sqlExpressionFactory.Equal(instance, arguments[0]);
        }

        if (method == s_stringEqualsStaticMethod)
        {
            return _sqlExpressionFactory.Equal(arguments[0], arguments[1]);
        }

        return null;
    }

    /// <summary>Translates string instance methods such as Substring, Replace and Trim; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateStringInstanceMethod(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        // String instance methods.
        if (method == s_substringOneArgMethod
            && instance is not null)
        {
            return TranslateSubstring(instance, arguments[0], null);
        }

        if (method == s_substringTwoArgMethod
            && instance is not null)
        {
            return TranslateSubstring(instance, arguments[0], arguments[1]);
        }

        if (method == s_replaceMethod
            && instance is not null)
        {
            return TranslateThreeArgumentFunction(
                "REPLACE",
                instance,
                arguments[0],
                arguments[1],
                typeof(string),
                instance.TypeMapping);
        }

        if (method == s_toUpperMethod
            && instance is not null)
        {
            return TranslateSingleArgumentFunction("UPPER", instance, typeof(string));
        }

        if (method == s_toLowerMethod
            && instance is not null)
        {
            return TranslateSingleArgumentFunction("LOWER", instance, typeof(string));
        }

        if (method == s_trimMethod
            && instance is not null)
        {
            return TranslateSingleArgumentFunction("TRIM", instance, typeof(string));
        }

        if (method == s_trimStartMethod
            && instance is not null)
        {
            return TranslateSingleArgumentFunction("LTRIM", instance, typeof(string));
        }

        if (method == s_trimEndMethod
            && instance is not null)
        {
            return TranslateSingleArgumentFunction("RTRIM", instance, typeof(string));
        }

        if (method == s_indexOfMethod
            && instance is not null)
        {
            return TranslateIndexOf(instance, arguments[0]);
        }

        if (method == s_padLeftMethod
            && instance is not null)
        {
            return TranslateThreeArgumentFunction(
                "LPAD",
                instance,
                arguments[0],
                arguments[1],
                typeof(string),
                instance.TypeMapping);
        }

        if (method == s_padRightMethod
            && instance is not null)
        {
            return TranslateThreeArgumentFunction(
                "RPAD",
                instance,
                arguments[0],
                arguments[1],
                typeof(string),
                instance.TypeMapping);
        }

        return null;
    }

    /// <summary>Translates the static string.Concat overloads; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateStringConcat(
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        // String static methods.
        if (method == s_stringConcatTwoArgMethod)
        {
            return TranslateTwoArgumentFunction("CONCAT", arguments[0], arguments[1], typeof(string));
        }

        if (method == s_stringConcatThreeArgMethod)
        {
            return TranslateThreeArgumentFunction(
                "CONCAT",
                arguments[0],
                arguments[1],
                arguments[2],
                typeof(string),
                null);
        }

        return null;
    }

    private SqlExpression TranslateStringIsNullOrEmpty(
        SqlExpression argument
    ) => _sqlExpressionFactory.OrElse(
        _sqlExpressionFactory.IsNull(argument),
        _sqlExpressionFactory.Equal(argument, _sqlExpressionFactory.Constant(string.Empty)));

    private SqlExpression TranslateContains(
        SqlExpression instance,
        SqlExpression argument
    )
    {
        var locateExpression = _sqlExpressionFactory.Function(
            "LOCATE",
            [
                argument,
                instance,
            ],
            nullable: true,
            argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
            typeof(int),
            s_intTypeMapping);

        return _sqlExpressionFactory.GreaterThan(locateExpression, _sqlExpressionFactory.Constant(0));
    }

    private SqlExpression TranslateStartsWith(
        SqlExpression instance,
        SqlExpression argument
    )
    {
        var lengthExpression = CreateCharacterLengthExpression(argument);
        var leftExpression = _sqlExpressionFactory.Function(
            "LEFT",
            [
                instance,
                lengthExpression,
            ],
            nullable: true,
            argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
            typeof(string),
            instance.TypeMapping);

        return _sqlExpressionFactory.AndAlso(
            _sqlExpressionFactory.IsNotNull(instance),
            _sqlExpressionFactory.AndAlso(
                _sqlExpressionFactory.IsNotNull(argument),
                _sqlExpressionFactory.Equal(leftExpression, argument)));
    }

    private SqlExpression TranslateEndsWith(
        SqlExpression instance,
        SqlExpression argument
    )
    {
        var lengthExpression = CreateCharacterLengthExpression(argument);
        var rightExpression = _sqlExpressionFactory.Function(
            "RIGHT",
            [
                instance,
                lengthExpression,
            ],
            nullable: true,
            argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
            typeof(string),
            instance.TypeMapping);

        return _sqlExpressionFactory.AndAlso(
            _sqlExpressionFactory.IsNotNull(instance),
            _sqlExpressionFactory.AndAlso(
                _sqlExpressionFactory.IsNotNull(argument),
                _sqlExpressionFactory.Equal(rightExpression, argument)));
    }

    private SqlExpression CreateCharacterLengthExpression(
        SqlExpression argument
    ) => _sqlExpressionFactory.Function(
        "CHAR_LENGTH",
        [
            argument,
        ],
        nullable: true,
        argumentsPropagateNullability: s_singleArgumentNullPropagation,
        typeof(int),
        s_intTypeMapping);

    private SqlExpression TranslateSubstring(
        SqlExpression instance,
        SqlExpression startIndex,
        SqlExpression? length
    )
    {
        // MySQL SUBSTRING is 1-based; .NET string.Substring is 0-based.
        var oneBasedStart = _sqlExpressionFactory.Add(startIndex, _sqlExpressionFactory.Constant(1));

        if (length is null)
        {
            return _sqlExpressionFactory.Function(
                "SUBSTRING",
                [
                    instance,
                    oneBasedStart,
                ],
                nullable: true,
                argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
                typeof(string),
                instance.TypeMapping);
        }

        return _sqlExpressionFactory.Function(
            "SUBSTRING",
            [
                instance,
                oneBasedStart,
                length,
            ],
            nullable: true,
            argumentsPropagateNullability: s_threeArgumentNullPropagation,
            typeof(string),
            instance.TypeMapping);
    }

    private SqlExpression TranslateIndexOf(
        SqlExpression instance,
        SqlExpression argument
    )
    {
        // LOCATE returns 1-based position; .NET IndexOf returns 0-based. Returns -1 if not found.
        var locateExpression = _sqlExpressionFactory.Function(
            "LOCATE",
            [
                argument,
                instance,
            ],
            nullable: true,
            argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
            typeof(int),
            s_intTypeMapping);

        return _sqlExpressionFactory.Subtract(locateExpression, _sqlExpressionFactory.Constant(1));
    }
}
