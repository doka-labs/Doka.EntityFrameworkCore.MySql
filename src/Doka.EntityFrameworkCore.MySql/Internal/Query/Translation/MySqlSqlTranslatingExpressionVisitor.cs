namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Adds MySQL-family scalar translations that require access to the relational
/// expression visitor rather than the method-call translator pipeline.
/// </summary>
/// <remarks>
/// MySQL and MariaDB both provide native variadic <c>LEAST</c> and
/// <c>GREATEST</c> functions, and both return <see langword="null" /> when any
/// argument is <see langword="null" />. Sources:
/// <see href="https://dev.mysql.com/doc/refman/8.4/en/comparison-operators.html">
/// MySQL 8.4 comparison functions</see>,
/// <see href="https://mariadb.com/docs/server/reference/sql-structure/operators/comparison-operators/least">
/// MariaDB LEAST</see>, and
/// <see href="https://mariadb.com/docs/server/reference/sql-structure/operators/comparison-operators/greatest">
/// MariaDB GREATEST</see>.
/// DateTime subtraction is translated through a private tick-valued SQL sentinel.
/// The SQL generator emits signed <c>TIMESTAMPDIFF(MICROSECOND) * 10</c>, which avoids
/// the database <c>TIME</c> range while preserving the engines' six-digit temporal
/// precision.
/// JSON construction expands the CLR <c>params</c> array into the engines'
/// variadic arguments. MySQL specifies an empty-or-valued list for
/// <c>JSON_ARRAY</c> and complete key/value pairs for <c>JSON_OBJECT</c>:
/// <see href="https://dev.mysql.com/doc/refman/8.4/en/json-creation-functions.html">
/// MySQL 8.4 JSON creation functions</see>. MariaDB exposes the same
/// <c>JSON_ARRAY</c> and <c>JSON_OBJECT</c> function contract in its server JSON
/// function reference.
/// EF Core 11's relational <c>JsonPathExists</c> contract maps to
/// <c>JSON_CONTAINS_PATH(json, 'one', path) = 1</c>. Both engine families define
/// that function as a one-or-all path existence check. Sources:
/// <see href="https://dev.mysql.com/doc/refman/8.4/en/json-search-functions.html">
/// MySQL 8.4 JSON search functions</see> and
/// <see href="https://mariadb.com/docs/server/reference/sql-functions/special-functions/json-functions/json_contains_path">
/// MariaDB JSON_CONTAINS_PATH</see>.
/// </remarks>
internal sealed partial class MySqlSqlTranslatingExpressionVisitor : RelationalSqlTranslatingExpressionVisitor
{
    private static readonly MethodInfo s_stringJoinArrayMethod = typeof(string).GetRuntimeMethod(
        nameof(string.Join),
        [
            typeof(string),
            typeof(string[]),
        ])!;

    private static readonly MethodInfo s_convertObjectToStringMethod = typeof(Convert).GetRuntimeMethod(
        nameof(Convert.ToString),
        [typeof(object)])!;

    private static readonly MethodInfo s_objectToStringMethod = typeof(object).GetRuntimeMethod(
        nameof(ToString),
        Type.EmptyTypes)!;

    private static readonly MethodInfo s_dateTimeOffsetToOffsetMethod = typeof(DateTimeOffset).GetRuntimeMethod(
        nameof(DateTimeOffset.ToOffset),
        [typeof(TimeSpan)])!;

    private static readonly MethodInfo s_jsonArrayMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonArray),
        [
            typeof(DbFunctions),
            typeof(object[]),
        ])!;

    private static readonly MethodInfo s_jsonObjectMethod = typeof(MySqlDbFunctionsExtensions).GetRuntimeMethod(
        nameof(MySqlDbFunctionsExtensions.JsonObject),
        [
            typeof(DbFunctions),
            typeof(object[]),
        ])!;

    private static readonly MethodInfo s_jsonPathExistsMethod =
        typeof(RelationalDbFunctionsExtensions).GetRuntimeMethod(
            nameof(RelationalDbFunctionsExtensions.JsonPathExists),
            [
                typeof(DbFunctions),
                typeof(object),
                typeof(string),
            ])!;

    private static readonly MethodInfo s_enumerableElementAtMethod = typeof(Enumerable)
        .GetRuntimeMethods()
        .Single(method => method is { Name: nameof(Enumerable.ElementAt), IsGenericMethodDefinition: true }
            && method.GetParameters() is
            [
                _,
                { ParameterType: var indexType },
            ]
            && indexType == typeof(int));

    private static readonly MethodInfo s_enumerableContainsMethod = typeof(Enumerable)
        .GetRuntimeMethods()
        .Single(method => method is { Name: nameof(Enumerable.Contains), IsGenericMethodDefinition: true }
            && method.GetParameters()
                .Length
            == 2);

    private static readonly MethodInfo s_convertEnumParameterToStringMethod =
        typeof(MySqlSqlTranslatingExpressionVisitor)
            .GetTypeInfo()
            .GetDeclaredMethod(nameof(ConvertEnumParameterToString))!;

    private static readonly MethodInfo s_validateDateTimeOffsetParameterMethod =
        typeof(MySqlSqlTranslatingExpressionVisitor)
            .GetTypeInfo()
            .GetDeclaredMethod(nameof(ValidateDateTimeOffsetParameter))!;

    private static readonly bool[] s_singleArgumentNullPropagation = [true];

    private static readonly bool[] s_twoArgumentNullPropagation =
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

    private readonly QueryCompilationContext _queryCompilationContext;

    private readonly ISqlExpressionFactory _sqlExpressionFactory;
    private readonly IRelationalTypeMappingSource _typeMappingSource;

    public MySqlSqlTranslatingExpressionVisitor(
        RelationalSqlTranslatingExpressionVisitorDependencies dependencies,
        QueryCompilationContext queryCompilationContext,
        QueryableMethodTranslatingExpressionVisitor queryableMethodTranslatingExpressionVisitor
    ) : base(dependencies, queryCompilationContext, queryableMethodTranslatingExpressionVisitor)
    {
        _sqlExpressionFactory = dependencies.SqlExpressionFactory;
        _typeMappingSource = dependencies.TypeMappingSource;
        _queryCompilationContext = queryCompilationContext;
    }

    /// <summary>
    /// Translates relational byte-array length before the base visitor treats it as
    /// an unsupported CLR array operation.
    /// </summary>
    protected override Expression VisitUnary(
        UnaryExpression unaryExpression
    )
    {
        if (unaryExpression.NodeType is ExpressionType.Not or ExpressionType.OnesComplement
            && IsSignedIntegralType(unaryExpression.Type))
        {
            if (Visit(unaryExpression.Operand) is not SqlExpression operand)
            {
                return QueryCompilationContext.NotTranslatedExpression;
            }

            return _sqlExpressionFactory.Function(
                MySqlSentinelContract.GetName(MySqlSentinelKind.OnesComplement),
                [operand],
                nullable: true,
                argumentsPropagateNullability: s_singleArgumentNullPropagation,
                unaryExpression.Type,
                operand.TypeMapping);
        }

        if (unaryExpression.NodeType == ExpressionType.ArrayLength
            && unaryExpression.Operand.Type == typeof(byte[]))
        {
            if (Visit(unaryExpression.Operand) is not SqlExpression operand)
            {
                return QueryCompilationContext.NotTranslatedExpression;
            }

            return _sqlExpressionFactory.Function(
                "LENGTH",
                [operand],
                nullable: true,
                argumentsPropagateNullability: s_singleArgumentNullPropagation,
                typeof(int));
        }

        return base.VisitUnary(unaryExpression);
    }

    /// <summary>
    /// Constructs the provider's lossless <see cref="DateTimeOffset" /> text shape
    /// from native <see cref="DateTime" /> and <see cref="TimeSpan" /> expressions.
    /// </summary>
    protected override Expression VisitNew(
        NewExpression newExpression
    )
    {
        var translation = base.VisitNew(newExpression);
        if (translation != QueryCompilationContext.NotTranslatedExpression)
        {
            return translation;
        }

        if (newExpression.Constructor?.DeclaringType != typeof(DateTimeOffset)
            || newExpression.Arguments is not [var dateTimeArgument, ..]
            || dateTimeArgument.Type != typeof(DateTime)
            || Visit(dateTimeArgument) is not SqlExpression dateTime)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        var offset = newExpression.Arguments.Count switch
        {
            1 => _sqlExpressionFactory.Constant(
                TimeSpan.Zero,
                _typeMappingSource.FindMapping(typeof(TimeSpan))),
            2 when Visit(newExpression.Arguments[1]) is SqlExpression translatedOffset =>
                TranslateDateTimeOffsetOffset(translatedOffset),
            _ => null,
        };

        if (offset is null)
        {
            return QueryCompilationContext.NotTranslatedExpression;
        }

        return _sqlExpressionFactory.Function(
            MySqlSentinelContract.GetName(MySqlSentinelKind.DateTimeOffsetConstruct),
            [
                dateTime,
                offset,
            ],
            nullable: true,
            argumentsPropagateNullability: s_twoArgumentNullPropagation,
            typeof(DateTimeOffset),
            _typeMappingSource.FindMapping(typeof(DateTimeOffset)));
    }
}
