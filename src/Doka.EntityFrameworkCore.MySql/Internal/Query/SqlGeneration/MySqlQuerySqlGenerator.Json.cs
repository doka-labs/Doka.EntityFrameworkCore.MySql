namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    /// <summary>
    /// Emits a composable <c>JSON_SET(document, path, value)</c> call for ExecuteUpdate.
    /// The path stays in the SQL expression tree so constant and parameterized array
    /// indices use the same escaping rules as JSON query translation.
    /// </summary>
    private void EmitJsonSet(
        SqlFunctionExpression expression
    )
    {
        var arguments = expression.Arguments
            ?? throw new InvalidOperationException($"The {expression.Name} sentinel requires three arguments.");

        if (arguments[1] is not SqlConstantExpression { Value: IReadOnlyList<PathSegment> path })
        {
            throw new InvalidOperationException(
                $"The {expression.Name} sentinel requires an IReadOnlyList<PathSegment> path.");
        }

        Sql.Append("JSON_SET(");
        Visit(arguments[0]);
        Sql.Append(", ");

        if (HasDynamicArrayIndex(path))
        {
            AppendDynamicJsonPath(path);
        }
        else
        {
            AppendStaticJsonPath(path);
        }

        Sql.Append(", ");
        Visit(arguments[2]);
        Sql.Append(")");
    }

    /// <summary>
    /// Emits JSON_TABLE-backed existence checks as a limited scalar subquery on MySQL.
    /// MySQL bug #114897 can reorder the correlated table function ahead of its source
    /// during EXISTS-to-semijoin optimization and silently return no rows. A scalar
    /// <c>SELECT 1 ... LIMIT 1</c> preserves EXISTS / NOT EXISTS semantics while avoiding
    /// the faulty semijoin transformation.
    /// </summary>
    protected override void GenerateExists(
        ExistsExpression existsExpression,
        bool negated
    )
    {
        ArgumentNullException.ThrowIfNull(existsExpression);

        var subquery = existsExpression.Subquery;
        if (!Profile.Engine.Has(EngineCapability.JsonTableExistsRequiresWorkaround)
            || subquery.Tables is not [MySqlJsonTableExpression, ..]
            || subquery.GroupBy.Count > 0
            || subquery.Having is not null
            || subquery.Limit is not null
            || subquery.Offset is not null)
        {
            base.GenerateExists(existsExpression, negated);
            return;
        }

        Sql.AppendLine("(");
        using (Sql.Indent())
        {
            Sql.Append("SELECT 1");
            GenerateFrom(subquery);

            if (subquery.Predicate is not null)
            {
                Sql.AppendLine();
                Sql.Append("WHERE ");
                Visit(subquery.Predicate);
            }

            Sql.AppendLine();
            Sql.Append("LIMIT 1");
        }

        Sql.AppendLine();
        Sql.Append(
            negated
                ? ") IS NULL"
                : ") IS NOT NULL");
    }

    /// <summary>
    /// Dispatches to the <see cref="MySqlJsonTableExpression" />-specific emitter when the
    /// table-valued-function expression is our JSON_TABLE shape; falls through to the base
    /// emitter for ordinary stored TVFs (no MySQL-specific TVFs other than JSON_TABLE today).
    /// </summary>
    protected override Expression VisitTableValuedFunction(
        TableValuedFunctionExpression tableValuedFunctionExpression
    )
    {
        ArgumentNullException.ThrowIfNull(tableValuedFunctionExpression);

        if (tableValuedFunctionExpression is MySqlJsonTableExpression jsonTableExpression)
        {
            return VisitJsonTableExpression(jsonTableExpression);
        }

        return base.VisitTableValuedFunction(tableValuedFunctionExpression);
    }

    /// <summary>
    /// Emits the cross-engine JSON_TABLE grammar both MySQL 8.0+ and MariaDB 10.6+ accept:
    /// <c>JSON_TABLE(json, '$[*]' COLUMNS (...)) AS alias</c>.
    /// Path strings reuse <see cref="AppendStaticJsonPath" /> / <see cref="AppendDynamicJsonPath" />
    /// so dynamic array indices (non-constant SqlExpressions) splice in through CONCAT the same
    /// way <see cref="VisitJsonScalar" /> handles them.
    /// </summary>
    private MySqlJsonTableExpression VisitJsonTableExpression(
        MySqlJsonTableExpression jsonTableExpression
    )
    {
        Sql.Append("JSON_TABLE(");

        if (jsonTableExpression.Path is { Count: > 0 } rowPath)
        {
            if (HasDynamicArrayIndex(rowPath))
            {
                // JSON_TABLE's path argument must be a literal SQL string, so a path that
                // splices a runtime expression cannot live there. Pre-extract the dynamic
                // subtree via JSON_EXTRACT(col, CONCAT('$...')) and let JSON_TABLE iterate
                // the resulting array via the literal '$[*]' row-source path. Both MySQL 8.x
                // and MariaDB 10.6+ accept this composition.
                Sql.Append("JSON_EXTRACT(");
                Visit(jsonTableExpression.JsonExpression);
                Sql.Append(", ");
                AppendDynamicJsonPath(rowPath);
                Sql.Append("), '$[*]'");
            }
            else
            {
                Visit(jsonTableExpression.JsonExpression);
                Sql.Append(", ");
                AppendStaticJsonPathForRowSource(rowPath);
            }
        }
        else
        {
            // No row-source path means "iterate over the top-level array elements" --
            // the standard expansion for a primitive collection without nested access.
            Visit(jsonTableExpression.JsonExpression);
            Sql.Append(", '$[*]'");
        }

        if (jsonTableExpression.ColumnInfos is { Count: > 0 } columnInfos)
        {
            Sql.Append(" COLUMNS (");

            // WHY: Keep JSON_TABLE column order and separator placement in one indexed pass.
            // ReSharper disable once ForCanBeConvertedToForeach
            // ReSharper disable once LoopCanBeConvertedToQuery
            for (var i = 0; i < columnInfos.Count; i++)
            {
                if (i > 0)
                {
                    Sql.Append(", ");
                }

                var column = columnInfos[i];

                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(column.Name));

                if (column.ForOrdinality)
                {
                    Sql.Append(" FOR ORDINALITY");
                    continue;
                }

                Sql.Append(" ");
                Sql.Append(
                    column.AsJson
                        ? "JSON"
                        : column.TypeMapping.StoreType);

                Sql.Append(" PATH ");

                if (column.Path is { Count: > 0 } columnPath)
                {
                    if (HasDynamicArrayIndex(columnPath))
                    {
                        AppendDynamicJsonPath(columnPath);
                    }
                    else
                    {
                        AppendStaticJsonPath(columnPath);
                    }
                }
                else
                {
                    // No per-column path -- the JSON_TABLE element itself (i.e. the row's whole
                    // JSON value); the standard JSON-path expression for "current row" is '$'.
                    Sql.Append("'$'");
                }
            }

            Sql.Append(")");
        }

        Sql.Append(")");
        Sql.Append(AliasSeparator);
        Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(jsonTableExpression.Alias));

        return jsonTableExpression;
    }
}
