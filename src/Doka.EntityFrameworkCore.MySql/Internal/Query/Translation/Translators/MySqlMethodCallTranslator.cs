namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMethodCallTranslator : IMethodCallTranslator
{
    private static readonly RelationalTypeMapping s_intTypeMapping = new IntTypeMapping("int", DbType.Int32);
    private static readonly bool[] s_singleArgumentNullPropagation = [true];

    private static readonly bool[] s_roundTwoArgumentNullPropagation =
    [
        true,
        true,
    ];

    private static readonly bool[] s_threeArgumentNullPropagation =
    [
        true,
        true,
        true,
    ];

    private readonly ISqlExpressionFactory _sqlExpressionFactory;

    public MySqlMethodCallTranslator(
        ISqlExpressionFactory sqlExpressionFactory
    )
    {
        _sqlExpressionFactory = sqlExpressionFactory ?? throw new ArgumentNullException(nameof(sqlExpressionFactory));
    }

    public SqlExpression? Translate(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments,
        IDiagnosticsLogger<DbLoggerCategory.Query> logger
    )
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(logger);

        return TranslateStringPredicate(instance, method, arguments)
            ?? TranslateStringInstanceMethod(instance, method, arguments)
            ?? TranslateStringConcat(method, arguments)
            ?? TranslateDbFunction(method, arguments)
            ?? TranslateJsonModification(method, arguments)
            ?? TranslateJsonInspection(method, arguments)
            ?? TranslateTemporalArithmetic(instance, method, arguments);
    }

    /// <summary>Translates the EF.Functions text search methods; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateDbFunction(
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        // EF.Functions extension methods.
        if (method == s_regexpMethod)
        {
            // EF.Functions.Regexp(input, pattern)
            // MySQL 8.0+: REGEXP_LIKE(input, pattern) -- scalar function
            // MariaDB: input REGEXP pattern -- infix operator (no REGEXP_LIKE function)
            // The typed sentinel contract lets the SQL generator select the engine grammar.
            return _sqlExpressionFactory.Function(
                MySqlSentinelContract.GetName(MySqlSentinelKind.RegularExpression),
                [
                    arguments[1],
                    arguments[2],
                ],
                nullable: true,
                argumentsPropagateNullability:
                [
                    true,
                    true,
                ],
                typeof(bool));
        }

        if (method == s_matchMethod)
        {
            // EF.Functions.Match(column, term) -> MATCH(column) AGAINST(term)
            // The typed sentinel preserves the compound MATCH ... AGAINST grammar.
            return _sqlExpressionFactory.Function(
                MySqlSentinelContract.GetName(MySqlSentinelKind.Match),
                [
                    arguments[1],
                    arguments[2],
                ],
                nullable: false,
                argumentsPropagateNullability:
                [
                    false,
                    false,
                ],
                typeof(bool));
        }

        if (method == s_matchBooleanMethod)
        {
            // EF.Functions.MatchInBooleanMode(column, term) -> MATCH(column) AGAINST(term IN BOOLEAN MODE)
            return _sqlExpressionFactory.Function(
                MySqlSentinelContract.GetName(MySqlSentinelKind.MatchBoolean),
                [
                    arguments[1],
                    arguments[2],
                ],
                nullable: false,
                argumentsPropagateNullability:
                [
                    false,
                    false,
                ],
                typeof(bool));
        }

        return null;
    }

    private SqlExpression TranslateSingleArgumentFunction(
        string functionName,
        SqlExpression argument,
        Type resultType
    ) => _sqlExpressionFactory.Function(
        functionName,
        [
            argument,
        ],
        nullable: true,
        argumentsPropagateNullability: s_singleArgumentNullPropagation,
        resultType,
        argument.TypeMapping);

    private SqlExpression TranslateTwoArgumentFunction(
        string functionName,
        SqlExpression arg1,
        SqlExpression arg2,
        Type resultType
    )
    {
        return _sqlExpressionFactory.Function(
            functionName,
            [
                arg1,
                arg2,
            ],
            nullable: true,
            argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
            resultType,
            arg1.TypeMapping);
    }

    private SqlExpression TranslateThreeArgumentFunction(
        string functionName,
        SqlExpression arg1,
        SqlExpression arg2,
        SqlExpression arg3,
        Type resultType,
        RelationalTypeMapping? typeMapping
    )
    {
        return _sqlExpressionFactory.Function(
            functionName,
            [
                arg1,
                arg2,
                arg3,
            ],
            nullable: true,
            argumentsPropagateNullability: s_threeArgumentNullPropagation,
            resultType,
            typeMapping ?? arg1.TypeMapping);
    }
}
