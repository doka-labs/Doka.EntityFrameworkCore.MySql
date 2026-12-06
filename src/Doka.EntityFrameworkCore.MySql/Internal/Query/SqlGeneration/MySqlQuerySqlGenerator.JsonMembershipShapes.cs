namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    /// <summary>Recognizes identity text projections without treating representation decoders as native JSON values.</summary>
    private static bool IsNativeJsonValueProjection(
        SqlExpression expression,
        string tableAlias,
        Type candidateType
    )
    {
        if (expression is ColumnExpression { Name: "value", TableAlias: var projectionAlias } column)
        {
            return projectionAlias == tableAlias
                && SameJsonScalarType(GetJsonCollectionCandidateType(column), candidateType);
        }

        // WHY: Names alone do not identify native functions. Unquoting a number changes
        // its JSON type, and unquoting SQL text alone can strip user-supplied quotes.
        // Only the provider's quote/unquote text identity can disappear from membership.
        return expression is SqlFunctionExpression
            {
                Name: "JSON_UNQUOTE",
                IsBuiltIn: true,
                Schema: null,
                Instance: null,
                Arguments:
                [
                    SqlFunctionExpression
                    {
                        Name: "JSON_QUOTE",
                        IsBuiltIn: true,
                        Schema: null,
                        Instance: null,
                        Arguments:
                        [
                            ColumnExpression { Name: "value", TableAlias: var valueAlias } value,
                        ],
                    },
                ],
            }
            && valueAlias == tableAlias
            && IsJsonTextType(GetJsonCollectionCandidateType(value))
            && IsJsonTextType(GetJsonCollectionCandidateType(expression))
            && IsJsonTextType(candidateType);
    }

    /// <summary>Compares JSON scalar representations while treating CLR char and string as JSON text.</summary>
    private static bool SameJsonScalarType(
        Type left,
        Type right
    ) => left == right || (IsJsonTextType(left) && IsJsonTextType(right));

    /// <summary>Identifies scalar CLR representations serialized as JSON strings.</summary>
    private static bool IsJsonTextType(
        Type type
    ) => type == typeof(string) || type == typeof(char);

    /// <summary>Checks whether a complete row-scalar projection can move into the membership count's WHERE.</summary>
    private static bool IsScalarJsonMembershipProjection(
        SqlExpression expression
    ) => expression switch
    {
        ColumnExpression or SqlConstantExpression or SqlParameterExpression => true,
        SqlBinaryExpression binary => IsScalarJsonMembershipProjection(binary.Left)
            && IsScalarJsonMembershipProjection(binary.Right),
        SqlUnaryExpression unary => IsScalarJsonMembershipProjection(unary.Operand),
        CaseExpression @case => IsScalarJsonMembershipCase(@case),
        CollateExpression collate => IsScalarJsonMembershipProjection(collate.Operand),
        LikeExpression like => IsScalarJsonMembershipProjection(like.Match)
            && IsScalarJsonMembershipProjection(like.Pattern)
            && (like.EscapeChar is null || IsScalarJsonMembershipProjection(like.EscapeChar)),
        JsonScalarExpression json => IsScalarJsonMembershipProjection(json.Json)
            && IsScalarJsonMembershipPath(json.Path),
        InExpression { Subquery: null } membership => IsScalarJsonMembershipProjection(membership.Item)
            && HasScalarJsonMembershipArguments(membership.Values)
            && (membership.Values is not null || membership.ValuesParameter is not null),
        AtTimeZoneExpression atTimeZone => IsScalarJsonMembershipProjection(atTimeZone.Operand)
            && IsScalarJsonMembershipProjection(atTimeZone.TimeZone),
        MySqlRecursiveTextCastExpression cast => IsScalarJsonMembershipProjection(cast.Operand),
        SqlFunctionExpression { Instance: null, TypeMapping: not null } function
            => IsScalarJsonMembershipFunction(function),

        // WHY: Window and aggregate results cannot move into WHERE; scalar subqueries
        // and unknown extension nodes keep their own scope instead of being flattened.
        _ => false,
    };

    /// <summary>Checks scalar function children while preserving the native interval-unit grammar boundary.</summary>
    private static bool IsScalarJsonMembershipFunction(
        SqlFunctionExpression function
    )
    {
        if (IsJsonMembershipAggregate(function))
        {
            return false;
        }

        if (function is { IsBuiltIn: true, Schema: null }
            && function.Name.Equals("TIMESTAMPDIFF", StringComparison.OrdinalIgnoreCase))
        {
            // WHY: The provider emits interval units as grammar fragments. Only this
            // closed first-argument grammar is safe; arbitrary SQL fragments remain
            // ineligible, and both datetime arguments still require scalar validation.
            return function.Arguments is
                    [SqlFragmentExpression { Sql: var unit }, var start, var end]
                && IsJsonMembershipTimestampDiffUnit(unit)
                && IsScalarJsonMembershipProjection(start)
                && IsScalarJsonMembershipProjection(end);
        }

        return HasScalarJsonMembershipArguments(function.Arguments);
    }

    /// <summary>Accepts the nine unprefixed native TIMESTAMPDIFF unit tokens without parsing arbitrary SQL.</summary>
    private static bool IsJsonMembershipTimestampDiffUnit(
        string unit
    ) => unit.Equals("MICROSECOND", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("SECOND", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("MINUTE", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("HOUR", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("DAY", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("WEEK", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("MONTH", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("QUARTER", StringComparison.OrdinalIgnoreCase)
        || unit.Equals("YEAR", StringComparison.OrdinalIgnoreCase);

    /// <summary>Rejects native aggregate calls, which EF represents with the same node type as scalar functions.</summary>
    private static bool IsJsonMembershipAggregate(
        SqlFunctionExpression function
    )
    {
        // WHY: SqlFunctionExpression has no aggregate flag. These native aggregate names
        // follow the MySQL/MariaDB aggregate references; mapped non-builtins retain EF's
        // scalar-function contract regardless of their names.
        return function.IsBuiltIn
            && (s_jsonMembershipAggregateNames.Contains(function.Name)
                || function.Name.Equals(
                    MySqlSentinelContract.GetName(MySqlSentinelKind.GroupConcat),
                    StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Checks every scalar function child without allocating traversal state or replacement expressions.</summary>
    private static bool HasScalarJsonMembershipArguments(
        IReadOnlyList<SqlExpression>? arguments
    )
    {
        // WHY: Niladic scalar functions have no children; indexed traversal avoids an interface enumerator.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < (arguments?.Count ?? 0); index++)
        {
            if (!IsScalarJsonMembershipProjection(arguments![index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Preserves searched/simple CASE semantics while rejecting unsafe expressions in every branch.</summary>
    private static bool IsScalarJsonMembershipCase(
        CaseExpression expression
    )
    {
        if ((expression.Operand is not null && !IsScalarJsonMembershipProjection(expression.Operand))
            || (expression.ElseResult is not null && !IsScalarJsonMembershipProjection(expression.ElseResult)))
        {
            return false;
        }

        // WHY: Every CASE arm participates in the expression's scope, including currently unreachable branches.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < expression.WhenClauses.Count; index++)
        {
            var clause = expression.WhenClauses[index];

            if (!IsScalarJsonMembershipProjection(clause.Test)
                || !IsScalarJsonMembershipProjection(clause.Result))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Retains dynamic JSON path indices only when they are row-scalar expressions.</summary>
    private static bool IsScalarJsonMembershipPath(
        IReadOnlyList<PathSegment> path
    )
    {
        // WHY: An aggregate or subquery can be hidden inside a dynamic path index as well as a function argument.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < path.Count; index++)
        {
            if (path[index].ArrayIndex is { } arrayIndex
                && !IsScalarJsonMembershipProjection(arrayIndex))
            {
                return false;
            }
        }

        return true;
    }
}
