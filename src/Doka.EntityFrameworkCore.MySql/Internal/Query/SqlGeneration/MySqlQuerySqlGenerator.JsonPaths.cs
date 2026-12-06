namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    /// <summary>
    /// Emits the raw <c>JSON_EXTRACT(&lt;json&gt;, '&lt;path&gt;')</c> expression, dispatching
    /// to the static-path / dynamic-path helper based on whether the path carries any
    /// non-constant array index. Shared by every <see cref="VisitJsonScalar" /> code path.
    /// </summary>
    private void EmitJsonExtract(
        JsonScalarExpression jsonScalarExpression
    )
    {
        Sql.Append("JSON_EXTRACT(");
        Visit(jsonScalarExpression.Json);
        Sql.Append(", ");

        if (HasDynamicArrayIndex(jsonScalarExpression.Path))
        {
            AppendDynamicJsonPath(jsonScalarExpression.Path);
        }
        else
        {
            AppendStaticJsonPath(jsonScalarExpression.Path);
        }

        Sql.Append(")");
    }

    private void AppendStaticJsonPath(
        IReadOnlyList<PathSegment> path
    )
    {
        var pathBuilder = new StringBuilder("$");

        var segmentCount = path.Count;

        // WHY: Index the stable JSON path without allocating an interface enumerator for each SQL path.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
        {
            var segment = path[segmentIndex];

            AppendPathSegmentLiteral(pathBuilder, segment);
        }

        Sql.Append(MySqlSqlLiteralGenerator.Generate(pathBuilder.ToString()));
    }

    /// <summary>
    /// Emits a static JSON path for a <c>JSON_TABLE</c> row-source argument. Differs from
    /// <see cref="AppendStaticJsonPath" /> by appending an <c>[*]</c> wildcard suffix when
    /// the path's last segment is a property name (e.g. <c>$.OwnedCollectionBranch</c>
    /// becomes <c>$.OwnedCollectionBranch[*]</c>) so JSON_TABLE iterates the elements of
    /// the array AT the path rather than treating the array as a single row. A trailing
    /// array-index segment (e.g. <c>$.Coll[0]</c>) targets one specific element and
    /// already produces a single-row source; no wildcard is appended.
    /// </summary>
    private void AppendStaticJsonPathForRowSource(
        IReadOnlyList<PathSegment> path
    )
    {
        var pathBuilder = new StringBuilder("$");

        var segmentCount = path.Count;

        // WHY: Index the stable JSON_TABLE path without an interface enumerator or a copied segment list.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
        {
            var segment = path[segmentIndex];

            AppendPathSegmentLiteral(pathBuilder, segment);
        }

        if (path[^1].PropertyName is not null)
        {
            pathBuilder.Append("[*]");
        }

        Sql.Append(MySqlSqlLiteralGenerator.Generate(pathBuilder.ToString()));
    }

    /// <summary>
    /// Escapes one property name at the JSON-path layer. The complete path is
    /// subsequently passed to <see cref="MySqlSqlLiteralGenerator" />, which
    /// handles SQL quoting without coupling JSON escaping to the session mode.
    /// </summary>
    private static string EscapeJsonPathPropertyName(
        string propertyName
    ) => IsSimpleIdentifier(propertyName)
        ? propertyName
        : BuildQuotedJsonPathSegment(propertyName);

    private static void AppendPathSegmentLiteral(
        StringBuilder pathBuilder,
        PathSegment segment
    )
    {
        if (segment.PropertyName is not null)
        {
            pathBuilder.Append('.');
            pathBuilder.Append(EscapeJsonPathPropertyName(segment.PropertyName));
        }
        else if (segment.ArrayIndex is SqlConstantExpression { Value: int constantIndex })
        {
            pathBuilder.Append('[');
            pathBuilder.Append(constantIndex.ToString(CultureInfo.InvariantCulture));
            pathBuilder.Append(']');
        }
    }

    private void AppendDynamicJsonPath(
        IReadOnlyList<PathSegment> path
    )
    {
        Sql.Append("CONCAT(");
        var pathBuilder = new StringBuilder("$");
        var hasArgument = false;

        var segmentCount = path.Count;

        // WHY: Index stable dynamic-path segments to avoid interface enumerators during SQL generation.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
        {
            var segment = path[segmentIndex];

            if (segment.PropertyName is not null)
            {
                pathBuilder.Append('.');
                pathBuilder.Append(EscapeJsonPathPropertyName(segment.PropertyName));
                continue;
            }

            if (segment.ArrayIndex is SqlConstantExpression { Value: int constantIndex })
            {
                pathBuilder.Append('[');
                pathBuilder.Append(constantIndex.ToString(CultureInfo.InvariantCulture));
                pathBuilder.Append(']');
                continue;
            }

            if (segment.ArrayIndex is not null)
            {
                pathBuilder.Append('[');
                AppendJsonPathConcatArgument(pathBuilder.ToString(), ref hasArgument);
                pathBuilder.Clear();
                pathBuilder.Append(']');

                Sql.Append(", CAST(");
                Visit(segment.ArrayIndex);
                Sql.Append(" AS CHAR)");
                hasArgument = true;
            }
        }

        AppendJsonPathConcatArgument(pathBuilder.ToString(), ref hasArgument);
        Sql.Append(")");
    }

    private void AppendJsonPathConcatArgument(
        string value,
        ref bool hasArgument
    )
    {
        if (hasArgument)
        {
            Sql.Append(", ");
        }

        Sql.Append(MySqlSqlLiteralGenerator.Generate(value));
        hasArgument = true;
    }

    private static bool HasDynamicArrayIndex(
        IReadOnlyList<PathSegment> path
    )
    {
        var segmentCount = path.Count;

        // WHY: Index the stable path to detect dynamic indices without allocating an interface enumerator.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
        {
            var segment = path[segmentIndex];

            if (segment.ArrayIndex is not null and not SqlConstantExpression)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSimpleIdentifier(
        string name
    )
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        var first = name[0];
        if (!(char.IsAsciiLetter(first) || first == '_'))
        {
            return false;
        }

        // WHY: The first character has different rules; start at one without slicing or skipping an enumerable.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var i = 1; i < name.Length; i++)
        {
            var c = name[i];
            if (!(char.IsAsciiLetterOrDigit(c) || c == '_'))
            {
                return false;
            }
        }

        return true;
    }

    private static string BuildQuotedJsonPathSegment(
        string name
    )
    {
        var sb = new StringBuilder(name.Length + 4);
        sb.Append('"');
        foreach (var c in name)
        {
            switch (c)
            {
                case '"':
                    sb.Append("\\\"");
                    break;
                case '\\':
                    sb.Append(@"\\");
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        sb.Append('"');

        return sb.ToString();
    }
}
