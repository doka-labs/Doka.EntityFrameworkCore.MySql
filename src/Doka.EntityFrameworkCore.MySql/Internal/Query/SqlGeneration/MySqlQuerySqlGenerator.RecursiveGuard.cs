namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    private const string RecursiveValuesAlias = "__doka_recursive_values";
    private const string RecursionGuardAlias = "__doka_recursion_guard";

    private MySqlRecursiveQueryPolicy? _recursiveQueryPolicy;
    private long _recursiveTextCapacityBytes;

    /// <summary>Preserves a control row even when the completed recursive result is empty.</summary>
    private void GenerateGuardedRecursiveSelect(
        SelectExpression select
    )
    {
        var shapes = _recursiveCteShapes
            ?? throw new InvalidOperationException("A recursive result requires its qualified definitions.");

        var ceiling = ResolveRecursionCeiling();

        var names = select
            .Projection
            .Select(projection => projection.Alias)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var projections = new List<ProjectionExpression>(select.Projection.Count + select.Orderings.Count + 2);
        var integerMapping = shapes.Values.First()
                .Frontier.MaximumDepth.TypeMapping
            ?? throw new InvalidOperationException("Recursive depth requires an integer type mapping.");

        AddRecursivePayloadProjections(select, projections, names, integerMapping);

        var payloadCount = projections.Count;
        var orderingNames = AddRecursiveOrderingProjections(select, projections, names);
        var presenceName = ReserveRecursiveName(names, "__doka_recursive_row");
        var limitName = ReserveRecursiveName(names, "__doka_recursive_limit");
        projections.Add(new ProjectionExpression(new SqlConstantExpression(1, integerMapping), presenceName));
        var payload = select
            .Update(
                select.Tables,
                select.Predicate,
                select.GroupBy,
                select.Having,
                projections,
                select.Orderings,
                select.Offset,
                select.Limit)
            .WithAlias(RecursiveValuesAlias);

        Sql.Append("SELECT ");
        AppendRecursiveOuterColumns(select, projections, payloadCount);
        AppendRecursiveColumn(RecursiveValuesAlias, presenceName);
        Sql.Append(", ");
        AppendRecursiveColumn(RecursionGuardAlias, limitName);
        Sql.AppendLine();
        Sql.AppendLine("FROM (");
        var parameters = AppendRecursionGuard(shapes, ceiling, limitName);

        Sql
            .Append(") AS ")
            .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(RecursionGuardAlias))
            .AppendLine();

        Sql.Append("LEFT JOIN ");
        Visit(payload);
        Sql.Append(" ON ");
        AppendRecursiveColumn(RecursionGuardAlias, limitName);
        Sql.AppendLine(" = 0");

        AppendRecursiveOrdering(select, orderingNames);

        _recursiveQueryPolicy =
            new MySqlRecursiveQueryPolicy(parameters.ToArray(), presenceName, limitName, payloadCount);
    }

    /// <summary>Names the server variable that bounds recursion on the configured engine.</summary>
    private string ResolveRecursionCeiling()
    {
        var engine = Profile.Engine;
        return engine.Has(EngineCapability.RecursiveCteLimitUsesMaxRecursiveIterations)
            ? "@@max_recursive_iterations"
            : engine.Has(EngineCapability.RecursiveCteLimitUsesCteMaxRecursionDepth)
                ? "@@cte_max_recursion_depth"
                : throw new InvalidOperationException("The configured engine has no qualified recursive-depth guard.");
    }

    /// <summary>Gives every visible projection a distinct private name, keeping ordinal order.</summary>
    private static void AddRecursivePayloadProjections(
        SelectExpression select,
        List<ProjectionExpression> projections,
        HashSet<string> names,
        RelationalTypeMapping integerMapping
    )
    {
        // WHY: A final EF SELECT can have empty or repeated labels, especially scalar
        // calculations and two entity projections. Derived tables need distinct real names;
        // preserve visible ordinal order while giving this private scope its own aliases.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < select.Projection.Count; index++)
        {
            projections.Add(
                new ProjectionExpression(
                    select.Projection[index].Expression,
                    ReserveRecursiveName(
                        names,
                        "__doka_recursive_col_" + index.ToString(CultureInfo.InvariantCulture))));
        }

        if (projections.Count == 0)
        {
            // WHY: EF prints SELECT 1 for an empty projection. Keep that visible placeholder
            // rather than changing its reader shape when the control columns are appended.
            projections.Add(
                new ProjectionExpression(
                    new SqlConstantExpression(1, integerMapping),
                    ReserveRecursiveName(names, "__doka_empty")));
        }
    }

    /// <summary>Writes the visible columns of the outer SELECT under their original labels.</summary>
    private void AppendRecursiveOuterColumns(
        SelectExpression select,
        List<ProjectionExpression> projections,
        int payloadCount
    )
    {
        // WHY: Only original visible columns precede the two private controls. Ordering-only
        // projections stay inside the derived result and never alter EF's materializer ordinals.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < payloadCount; index++)
        {
            AppendRecursiveColumn(RecursiveValuesAlias, projections[index].Alias);

            if (index < select.Projection.Count
                && select.Projection[index].Alias.Length != 0)
            {
                Sql
                    .Append(" AS ")
                    .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(select.Projection[index].Alias));
            }

            Sql.Append(", ");
        }
    }

    /// <summary>Writes the single-row guard that reports a reached depth or text limit and returns the depth parameters it read.</summary>
    private HashSet<string> AppendRecursionGuard(
        Dictionary<int, MySqlRecursiveCteShape> shapes,
        string ceiling,
        string limitName
    )
    {
        var parameters = new HashSet<string>(StringComparer.Ordinal);

        using (Sql.Indent())
        {
            Sql.Append("SELECT CASE WHEN ");
            var first = true;

            foreach (var shape in shapes.Values)
            {
                if (!first)
                {
                    Sql.Append(" OR ");
                }

                // WHY: Both engines need a final empty iteration. Equality to their ceiling
                // is therefore unsafe even when the semantic depth counts the anchor as zero.
                Visit(shape.Frontier.MaximumDepth);
                Sql
                    .Append(" >= ")
                    .Append(ceiling);

                first = false;

                if (shape.Frontier.MaximumDepth is SqlParameterExpression parameter)
                {
                    parameters.Add(parameter.Name);
                }
            }

            Sql.Append(" THEN 1");

            if (_recursiveTextCapacityBytes != 0)
            {
                // WHY: A finite CHAR bound can still return NULL when its declared or
                // actual encoded size exceeds the native packet limit. Worst-case charset
                // bytes give a conservative per-string proof; equality is natively allowed.
                Sql
                    .Append(" WHEN ")
                    .Append(_recursiveTextCapacityBytes.ToString(CultureInfo.InvariantCulture))
                    .Append(" > @@max_allowed_packet THEN 2");
            }

            Sql
                .Append(" ELSE 0 END AS ")
                .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(limitName));

            Sql.AppendLine();
        }

        return parameters;
    }

    /// <summary>Repeats the ordering on the outer result, where the server guarantees it.</summary>
    private void AppendRecursiveOrdering(
        SelectExpression select,
        string[] orderingNames
    )
    {
        if (orderingNames.Length != 0)
        {
            Sql.Append("ORDER BY ");

            // WHY: Native derived-table ordering alone is not an outer result-order guarantee.
            // ReSharper disable once ForCanBeConvertedToForeach
            // ReSharper disable once LoopCanBeConvertedToQuery
            for (var index = 0; index < orderingNames.Length; index++)
            {
                if (index != 0)
                {
                    Sql.Append(", ");
                }

                AppendRecursiveColumn(RecursiveValuesAlias, orderingNames[index]);

                if (!select.Orderings[index].IsAscending)
                {
                    Sql.Append(" DESC");
                }
            }
        }
    }

    /// <summary>Carries sort keys without changing a DISTINCT result's visible equivalence classes.</summary>
    private static string[] AddRecursiveOrderingProjections(
        SelectExpression select,
        List<ProjectionExpression> projections,
        HashSet<string> names
    )
    {
        var result = new string[select.Orderings.Count];

        // WHY: Paired indexed access keeps each actual ordering direction aligned with its alias.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < result.Length; index++)
        {
            var expression = select.Orderings[index].Expression;
            var projection = projections.Find(candidate => candidate.Expression.Equals(expression));

            if (projection is null)
            {
                if (select.IsDistinct)
                {
                    throw new InvalidOperationException(
                        "A recursive DISTINCT result must project its outer ordering keys.");
                }

                projection =
                    new ProjectionExpression(expression, ReserveRecursiveName(names, "__doka_recursive_order"));

                projections.Add(projection);
            }

            result[index] = projection.Alias;
        }

        return result;
    }

    /// <summary>Emits qualified generated identifiers without interpreting SQL text.</summary>
    private void AppendRecursiveColumn(
        string alias,
        string name
    ) => Sql
        .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(alias))
        .Append(".")
        .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(name));

    /// <summary>Reserves a short statement-local output name outside the user's projected aliases.</summary>
    private static string ReserveRecursiveName(
        HashSet<string> names,
        string prefix
    )
    {
        var name = prefix;
        var suffix = 0;

        while (!names.Add(name))
        {
            name = prefix + "_" + (++suffix).ToString(CultureInfo.InvariantCulture);
        }

        return name;
    }
}
