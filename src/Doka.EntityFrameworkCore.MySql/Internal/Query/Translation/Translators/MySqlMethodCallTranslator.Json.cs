namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMethodCallTranslator
{
    /// <summary>Translates the JSON modification functions; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateJsonModification(
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        // JSON manipulation functions.
        if (method == s_jsonSetMethod)
        {
            return _sqlExpressionFactory.Function(
                "JSON_SET",
                [
                    arguments[1],
                    arguments[2],
                    arguments[3],
                ],
                nullable: true,
                argumentsPropagateNullability: s_threeArgumentNullPropagation,
                typeof(string));
        }

        if (method == s_jsonReplaceMethod)
        {
            return _sqlExpressionFactory.Function(
                "JSON_REPLACE",
                [
                    arguments[1],
                    arguments[2],
                    arguments[3],
                ],
                nullable: true,
                argumentsPropagateNullability: s_threeArgumentNullPropagation,
                typeof(string));
        }

        if (method == s_jsonRemoveMethod)
        {
            return _sqlExpressionFactory.Function(
                "JSON_REMOVE",
                [
                    arguments[1],
                    arguments[2],
                ],
                nullable: true,
                argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
                typeof(string));
        }

        return null;
    }

    /// <summary>Translates the JSON inspection functions; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateJsonInspection(
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        // JSON inspection functions.
        if (method == s_jsonDepthMethod)
        {
            return _sqlExpressionFactory.Function(
                "JSON_DEPTH",
                [
                    arguments[1],
                ],
                nullable: true,
                argumentsPropagateNullability: s_singleArgumentNullPropagation,
                typeof(int),
                s_intTypeMapping);
        }

        if (method == s_jsonLengthMethod)
        {
            return _sqlExpressionFactory.Function(
                "JSON_LENGTH",
                [
                    arguments[1],
                ],
                nullable: true,
                argumentsPropagateNullability: s_singleArgumentNullPropagation,
                typeof(int),
                s_intTypeMapping);
        }

        if (method == s_jsonTypeMethod)
        {
            return TranslateSingleArgumentFunction("JSON_TYPE", arguments[1], typeof(string));
        }

        if (method == s_jsonKeysMethod)
        {
            return TranslateSingleArgumentFunction("JSON_KEYS", arguments[1], typeof(string));
        }

        if (method == s_jsonContainsMethod)
        {
            return TranslateTwoArgumentFunction("JSON_CONTAINS", arguments[1], arguments[2], typeof(bool));
        }

        return null;
    }
}
