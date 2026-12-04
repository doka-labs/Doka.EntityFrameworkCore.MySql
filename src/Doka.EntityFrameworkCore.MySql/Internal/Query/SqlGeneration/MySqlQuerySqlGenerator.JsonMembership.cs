namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    private static readonly HashSet<string> s_jsonMembershipAggregateNames =
    [
        with(StringComparer.OrdinalIgnoreCase),
        "AVG",
        "BIT_AND",
        "BIT_OR",
        "BIT_XOR",
        "COUNT",
        "GROUP_CONCAT",
        "JSON_ARRAYAGG",
        "JSON_OBJECTAGG",
        "MAX",
        "MIN",
        "ST_COLLECT",
        "STD",
        "STDDEV",
        "STDDEV_POP",
        "STDDEV_SAMP",
        "SUM",
        "VAR_POP",
        "VAR_SAMP",
        "VARIANCE",
    ];

    /// <summary>
    /// Wraps a restricted <c>IN</c> subquery in a derived table. MySQL and
    /// MariaDB reject <c>LIMIT</c> directly below <c>IN</c>, <c>ALL</c>,
    /// <c>ANY</c>, or <c>SOME</c>. MySQL also rejects a mutation that reads its
    /// target table without an intervening derived-table boundary.
    /// The outer <c>SELECT *</c> preserves the single-column and NULL semantics of the
    /// original <see cref="InExpression" />.
    /// </summary>
    protected override void GenerateIn(
        InExpression inExpression,
        bool negated
    )
    {
        ArgumentNullException.ThrowIfNull(inExpression);

        var subquery = inExpression.Subquery;

        if (TryGenerateJsonCollectionContains(inExpression, negated))
        {
            return;
        }

        var requiresLimitIsolation = subquery is { Limit: not null } or { Offset: not null };
        var requiresTargetIsolation = subquery is not null && RequiresMutationTargetIsolation(subquery);

        if (!requiresLimitIsolation
            && !requiresTargetIsolation)
        {
            GenerateMembershipOperand(inExpression.Item);
            Sql.Append(
                negated
                    ? " NOT IN ("
                    : " IN (");

            if (inExpression.Values is not null)
            {
                // WHY: The index controls IN-value separators without a second traversal or iterator pipeline.
                // ReSharper disable once ForCanBeConvertedToForeach
                // ReSharper disable once LoopCanBeConvertedToQuery
                for (var index = 0; index < inExpression.Values.Count; index++)
                {
                    if (index > 0)
                    {
                        Sql.Append(", ");
                    }

                    Visit(inExpression.Values[index]);
                }
            }
            else
            {
                Sql.AppendLine();

                using (Sql.Indent())
                {
                    Visit(inExpression.Subquery);
                }

                Sql.AppendLine();
            }

            Sql.Append(")");
            return;
        }

        GenerateMembershipOperand(inExpression.Item);
        Sql.Append(
            negated
                ? " NOT IN ("
                : " IN (");

        Sql.AppendLine();

        using (Sql.Indent())
        {
            Sql.AppendLine("SELECT *");
            Sql.AppendLine("FROM (");

            using (Sql.Indent())
            {
                Visit(subquery!);
            }

            Sql.AppendLine();
            Sql.Append(") AS ");
            Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier("__doka_isolated_subquery"));
        }

        Sql.AppendLine();
        Sql.Append(")");
    }

    /// <summary>
    /// Emits scalar JSON membership for a primitive collection.
    /// </summary>
    /// <remarks>
    /// MySQL can decorrelate a rowset-returning <c>IN</c> subquery before
    /// evaluating its <c>JSON_TABLE</c> input, which loses the current
    /// outer-row value. Native uncomposed membership becomes direct
    /// <c>JSON_CONTAINS</c>, while independent decoded parameter/constant rowsets
    /// remain <c>IN</c> subqueries. Filtered or naturally paginated membership becomes
    /// a correlated scalar count, a shape both engines evaluate against the
    /// current row.
    /// </remarks>
    private bool TryGenerateJsonCollectionContains(
        InExpression inExpression,
        bool negated
    )
    {
        if (inExpression.Subquery is not
            {
                Tables: [MySqlJsonTableExpression jsonTable],
                Predicate: var predicate,
                GroupBy: [],
                Having: null,
                IsDistinct: var isDistinct,
                Orderings: var orderings,
                Limit: var limit,
                Offset: var offset,
                Projection:
                [
                    { Expression: var valueProjection },
                ],
            }
            || !IsScalarJsonMembershipProjection(valueProjection))
        {
            return false;
        }

        var candidateType = GetJsonCollectionCandidateType(inExpression.Item);

        if (predicate is null
            && !isDistinct
            && orderings.Count == 0
            && limit is null
            && offset is null
            && IsNativeJsonValueProjection(valueProjection, jsonTable.Alias, candidateType)
            && CanUseNativeJsonCandidate(inExpression.Item.Type)
            && CanUseNativeJsonCandidate(candidateType)
            && TryGenerateNativeJsonMembership(inExpression, jsonTable, candidateType, negated))
        {
            return true;
        }

        // WHY: Independent decoded collections must remain IN subqueries so the
        // optimizer can materialize their JSON rowset once. A scalar COUNT introduces
        // an outer-row dependency; correlated and composed collection safeguards stay intact.
        if (jsonTable.JsonExpression is SqlParameterExpression or SqlConstantExpression
            && jsonTable.Path is null or { Count: 0 }
            && valueProjection is not ColumnExpression
            && predicate is null
            && !isDistinct
            && orderings.Count == 0
            && limit is null
            && offset is null)
        {
            return false;
        }

        if (isDistinct
            || !HasNaturalJsonTableOrdering(orderings, jsonTable)
            || ((limit is not null || offset is not null) && predicate is not null))
        {
            return false;
        }

        GenerateCountedJsonMembership(
            inExpression,
            jsonTable,
            valueProjection,
            predicate,
            limit,
            offset,
            negated);

        return true;
    }

    /// <summary>Writes membership through JSON_CONTAINS or a decoded string comparison when the collection is a native JSON value.</summary>
    private bool TryGenerateNativeJsonMembership(
        InExpression inExpression,
        MySqlJsonTableExpression jsonTable,
        Type candidateType,
        bool negated
    )
    {
        var valueColumn = jsonTable.ColumnInfos?.SingleOrDefault(column => column.Name == "value");
        var wholeDocument = jsonTable.Path is null or { Count: 0 }
            && valueColumn?.Path is null or { Count: 0 };

        // WHY: Converters define the actual JSON scalar type. Whole-document membership
        // also cannot stand in for a bound row path or an owned member projection.
        if ((candidateType == typeof(string) || candidateType == typeof(char))
            && (!wholeDocument || !Profile.Engine.Has(EngineCapability.JsonContainsComparesDecodedStrings)))
        {
            GenerateDecodedJsonStringMembership(jsonTable, inExpression.Item, negated);

            return true;
        }

        if (wholeDocument)
        {
            if (negated)
            {
                Sql.Append("NOT ");
            }

            Sql.Append("JSON_CONTAINS(");
            Visit(jsonTable.JsonExpression);
            Sql.Append(", ");
            GenerateJsonCollectionCandidate(inExpression.Item);
            Sql.Append(")");

            return true;
        }

        return false;
    }

    /// <summary>Writes membership as a row count over the JSON table, bounded by its predicate, offset and limit.</summary>
    private void GenerateCountedJsonMembership(
        InExpression inExpression,
        MySqlJsonTableExpression jsonTable,
        SqlExpression valueProjection,
        SqlExpression? predicate,
        SqlExpression? limit,
        SqlExpression? offset,
        bool negated
    )
    {
        var ordinalityColumnName = GetOrdinalityColumnName(jsonTable);

        Sql.Append("(");
        Sql.AppendLine();

        using (Sql.Indent())
        {
            Sql.AppendLine("SELECT COUNT(*)");
            Sql.Append("FROM ");
            Visit(jsonTable);
            Sql.AppendLine();
            Sql.Append("WHERE ");

            if (predicate is not null)
            {
                // WHY: OR and null-compensation branches must remain grouped
                // before the appended null-safe membership comparison.
                Sql.Append("(");
                Visit(predicate);
                Sql.Append(") AND ");
            }

            // WHY: Reconstructing a bare column discards the type-mapping pipeline's
            // Binary16, Base64, temporal and model-converter representation decoders.
            // The raw comparison has no AST parent to group complete operands;
            // unconditional grouping also preserves IS NULL and future predicate shapes.
            GenerateMembershipOperand(valueProjection);
            Sql.Append(" <=> ");
            GenerateMembershipOperand(inExpression.Item);

            if (offset is not null)
            {
                Sql.Append(" AND ");
                Visit(
                    new ColumnExpression(
                        ordinalityColumnName,
                        jsonTable.Alias,
                        typeof(int),
                        RelationalTypeMapping.NullMapping,
                        nullable: false));

                Sql.Append(" > ");
                Visit(offset);
            }

            if (limit is not null)
            {
                Sql.Append(" AND ");
                Visit(
                    new ColumnExpression(
                        ordinalityColumnName,
                        jsonTable.Alias,
                        typeof(int),
                        RelationalTypeMapping.NullMapping,
                        nullable: false));

                Sql.Append(" <= ");

                if (offset is not null)
                {
                    Sql.Append("(");
                    Visit(offset);
                    Sql.Append(" + ");
                    Visit(limit);
                    Sql.Append(")");
                }
                else
                {
                    Visit(limit);
                }
            }
        }

        Sql.AppendLine();
        Sql.Append(
            negated
                ? ") = 0"
                : ") > 0");
    }

    private static bool CanUseNativeJsonCandidate(
        Type itemType
    )
    {
        itemType = itemType.UnwrapNullableType();

        return itemType.IsEnum
            || itemType == typeof(bool)
            || itemType == typeof(string)
            || itemType == typeof(char)
            || itemType == typeof(byte)
            || itemType == typeof(sbyte)
            || itemType == typeof(short)
            || itemType == typeof(ushort)
            || itemType == typeof(int)
            || itemType == typeof(uint)
            || itemType == typeof(long)
            || itemType == typeof(ulong)
            || itemType == typeof(float)
            || itemType == typeof(double)
            || itemType == typeof(decimal);
    }

    /// <summary>Uses the representation serialized into JSON rather than the model-side CLR type.</summary>
    private static Type GetJsonCollectionCandidateType(
        SqlExpression item
    ) => (item.TypeMapping?.Converter?.ProviderClrType ?? item.Type).UnwrapNullableType();

    private static bool HasNaturalJsonTableOrdering(
        IReadOnlyList<OrderingExpression> orderings,
        MySqlJsonTableExpression jsonTable
    ) => orderings.Count == 0
        || (orderings is
            [
                {
                    IsAscending: true,
                    Expression: ColumnExpression { Name: var columnName, TableAlias: var orderingAlias },
                },
            ]
            && orderingAlias == jsonTable.Alias
            && columnName == GetOrdinalityColumnName(jsonTable));

    private static string GetOrdinalityColumnName(
        MySqlJsonTableExpression jsonTable
    ) => (jsonTable.ColumnInfos
            ?? throw new UnreachableException("A translated JSON_TABLE rowset must declare its columns."))
        .Single(static column => column.ForOrdinality)
        .Name;

    private void GenerateJsonCollectionCandidate(
        SqlExpression item
    )
    {
        if (GetJsonCollectionCandidateType(item) == typeof(bool))
        {
            Sql.Append("JSON_EXTRACT(CASE WHEN ");
            Visit(item);
            Sql.Append(" IS NULL THEN 'null' WHEN ");
            Visit(item);
            Sql.Append(" THEN 'true' ELSE 'false' END, '$')");
            return;
        }

        Sql.Append("JSON_EXTRACT(JSON_ARRAY(");
        GenerateJsonStringCandidate(item);
        Sql.Append("), '$[0]')");
    }

    /// <summary>Aligns JSON string encodings without folding case, accents or significant spaces.</summary>
    private void GenerateJsonStringCandidate(
        SqlExpression item
    )
    {
        var candidateType = GetJsonCollectionCandidateType(item);

        if (candidateType == typeof(string)
            || candidateType == typeof(char))
        {
            // WHY: JSON strings are UTF-8. Binary comparison or native JSON construction from
            // a Latin1 column must first represent the same Unicode value in that encoding.
            Sql.Append("CONVERT(");
            Visit(item);
            Sql.Append(" USING utf8mb4)");
        }
        else
        {
            Visit(item);
        }
    }

    /// <summary>
    /// Parenthesizes a complete scalar operand in an IN or null-safe membership comparison.
    /// </summary>
    /// <remarks>
    /// EF Core can produce a predicate as the tested value from a custom
    /// function translation. MySQL and MariaDB require that predicate to be
    /// grouped before it can be compared with a boolean value list or another
    /// predicate. Grouping every complete operand preserves operator precedence
    /// independently of its node type and is semantics-neutral for scalar values.
    /// </remarks>
    private void GenerateMembershipOperand(
        SqlExpression item
    )
    {
        Sql.Append("(");
        Visit(item);
        Sql.Append(")");
    }
}
