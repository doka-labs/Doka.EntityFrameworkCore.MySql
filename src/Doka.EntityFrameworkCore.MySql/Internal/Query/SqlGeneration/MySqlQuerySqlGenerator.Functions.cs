namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    /// <summary>
    /// Intercepts typed provider sentinels for MySQL-specific compound SQL
    /// expressions such as <c>MATCH(...) AGAINST(...)</c>.
    /// </summary>
    protected override Expression VisitSqlFunction(
        SqlFunctionExpression sqlFunctionExpression
    )
    {
        ArgumentNullException.ThrowIfNull(sqlFunctionExpression);

        if (!MySqlSentinelContract.IsSentinelName(sqlFunctionExpression.Name))
        {
            return base.VisitSqlFunction(sqlFunctionExpression);
        }

        var arguments = sqlFunctionExpression.Arguments ?? Array.Empty<SqlExpression>();
        var sentinel = MySqlSentinelContract.Resolve(sqlFunctionExpression.Name, arguments.Count);

        // WHY: Every sentinel kind has exactly one emitter; an unknown kind is a provider defect.
        if (!TryEmitTextSentinel(sqlFunctionExpression, arguments, sentinel)
            && !TryEmitTemporalSentinel(sqlFunctionExpression, sentinel)
            && !TryEmitOperatorSentinel(sqlFunctionExpression, arguments, sentinel))
        {
            throw new UnreachableException();
        }

        return sqlFunctionExpression;
    }

    /// <summary>Emits text, JSON and aggregate-ordering sentinels.</summary>
    private bool TryEmitTextSentinel(
        SqlFunctionExpression expression,
        IReadOnlyList<SqlExpression> arguments,
        MySqlSentinel sentinel
    )
    {
        switch (sentinel.Kind)
        {
            case MySqlSentinelKind.JsonSet:
                EmitJsonSet(expression);
                return true;

            case MySqlSentinelKind.RegularExpression:
                EmitRegularExpression(expression);
                return true;

            case MySqlSentinelKind.Match:
            case MySqlSentinelKind.MatchBoolean:
                EmitMatch(arguments, booleanMode: sentinel.Kind == MySqlSentinelKind.MatchBoolean);
                return true;

            case MySqlSentinelKind.GroupConcat:
                EmitGroupConcat(expression);
                return true;

            case MySqlSentinelKind.OrderAscending:
            case MySqlSentinelKind.OrderDescending:
                Visit(arguments[0]);
                Sql.Append(
                    sentinel.Kind == MySqlSentinelKind.OrderAscending
                        ? " ASC"
                        : " DESC");

                return true;

            case MySqlSentinelKind.GuidToString:
                EmitGuidToString(arguments[0]);
                return true;

            case MySqlSentinelKind.StringJsonDecode:
                EmitStringJsonDecode(arguments[0]);
                return true;

            case MySqlSentinelKind.TimeSpanJsonDecode:
                EmitTimeSpanJsonDecode(arguments[0]);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Emits date and time sentinels.</summary>
    private bool TryEmitTemporalSentinel(
        SqlFunctionExpression expression,
        MySqlSentinel sentinel
    )
    {
        switch (sentinel.Kind)
        {
            case MySqlSentinelKind.DateTimeOffsetNow:
            case MySqlSentinelKind.DateTimeOffsetUtcNow:
                EmitDateTimeOffsetNow(utc: sentinel.Kind == MySqlSentinelKind.DateTimeOffsetUtcNow);
                return true;

            case MySqlSentinelKind.DateTimeOffsetDateTime:
                EmitDateTimeOffsetDateTime(expression);
                return true;

            case MySqlSentinelKind.DateTimeOffsetUtcDateTime:
                EmitDateTimeOffsetUtcDateTime(expression);
                return true;

            case MySqlSentinelKind.DateTimeOffsetLocalDateTime:
                EmitDateTimeOffsetLocalDateTime(expression);
                return true;

            case MySqlSentinelKind.DateTimeOffsetConstruct:
                EmitDateTimeOffsetConstruct(expression);
                return true;

            case MySqlSentinelKind.DateTimeOffsetToOffset:
                EmitDateTimeOffsetToOffset(expression);
                return true;

            case MySqlSentinelKind.DateTimeOffsetSubtractTimeSpan:
                EmitDateTimeOffsetSubtractTimeSpan(expression);
                return true;

            case MySqlSentinelKind.DateTimeDifferenceTicks:
                EmitDateTimeDifferenceTicks(expression);
                return true;

            case MySqlSentinelKind.TimeDifferenceTicks:
                EmitTimeDifferenceTicks(expression);
                return true;

            case MySqlSentinelKind.TimeOfDayTicks:
                EmitTimeOfDayTicks(expression);
                return true;

            case MySqlSentinelKind.DateAdd:
            case MySqlSentinelKind.TimeAdd:
                EmitDateAdd(
                    expression,
                    sentinel.IntervalUnit
                    ?? throw new InvalidOperationException("Date/time addition sentinel has no interval unit."));

                return true;

            default:
                return false;
        }
    }

    /// <summary>Emits logical and bitwise operator sentinels.</summary>
    private bool TryEmitOperatorSentinel(
        SqlFunctionExpression expression,
        IReadOnlyList<SqlExpression> arguments,
        MySqlSentinel sentinel
    )
    {
        switch (sentinel.Kind)
        {
            case MySqlSentinelKind.IsNotTrue:
                Sql.Append("((");
                Visit(arguments[0]);
                Sql.Append(") IS NOT TRUE)");
                return true;

            case MySqlSentinelKind.LeftShift:
            case MySqlSentinelKind.RightShift:
                EmitShift(expression, isRightShift: sentinel.Kind == MySqlSentinelKind.RightShift);
                return true;

            case MySqlSentinelKind.OnesComplement:
                Sql.Append("CAST((~");
                Visit(arguments[0]);
                Sql.Append(") AS SIGNED)");
                return true;

            default:
                return false;
        }
    }

    private void EmitMatch(
        IReadOnlyList<SqlExpression> arguments,
        bool booleanMode
    )
    {
        Sql.Append("MATCH(");
        Visit(arguments[0]);
        Sql.Append(") AGAINST(");
        Visit(arguments[1]);

        if (booleanMode)
        {
            Sql.Append(" IN BOOLEAN MODE");
        }

        Sql.Append(")");
    }

    private void EmitRegularExpression(
        SqlFunctionExpression expression
    )
    {
        var arguments = GetRequiredArguments(expression, 2);
        var input = arguments[0];
        var pattern = arguments[1];

        Sql.Append("(CASE WHEN ");
        Visit(pattern);
        Sql.Append(" = '' THEN TRUE ELSE ");

        if (!Profile.Engine.Has(EngineCapability.RegexpLikeFunction))
        {
            Visit(input);
            Sql.Append(" REGEXP ");
            Visit(pattern);
        }
        else
        {
            Sql.Append("REGEXP_LIKE(");
            Visit(input);
            Sql.Append(", ");
            Visit(pattern);
            Sql.Append(")");
        }

        Sql.Append(" END)");
    }

    /// <summary>
    /// Emits MySQL's ordered aggregate grammar:
    /// <c>GROUP_CONCAT(value ORDER BY ... SEPARATOR separator)</c>.
    /// </summary>
    private void EmitGroupConcat(
        SqlFunctionExpression expression
    )
    {
        var arguments = expression.Arguments
            ?? throw new InvalidOperationException(
                $"The {expression.Name} sentinel requires at least two arguments.");

        Sql.Append("GROUP_CONCAT(");
        Visit(arguments[0]);

        if (arguments.Count > 2)
        {
            Sql.Append(" ORDER BY ");

            for (var index = 2; index < arguments.Count; index++)
            {
                if (index > 2)
                {
                    Sql.Append(", ");
                }

                Visit(arguments[index]);
            }
        }

        Sql.Append(" SEPARATOR ");
        Visit(arguments[1]);
        Sql.Append(")");
    }

    private void EmitGuidToString(
        SqlExpression hexadecimal
    )
    {
        Sql.Append("LOWER(CONCAT(");
        EmitSubstring(hexadecimal, 1, 8);
        Sql.Append(", '-', ");
        EmitSubstring(hexadecimal, 9, 4);
        Sql.Append(", '-', ");
        EmitSubstring(hexadecimal, 13, 4);
        Sql.Append(", '-', ");
        EmitSubstring(hexadecimal, 17, 4);
        Sql.Append(", '-', ");
        EmitSubstring(hexadecimal, 21, 12);
        Sql.Append("))");
    }

    private void EmitStringJsonDecode(
        SqlExpression value
    )
    {
        // MariaDB 10.11 assigns CONVERT(... USING utf8mb4) the same implicit
        // coercibility as a column. Quote/unquote makes the decoded value
        // coercible on every supported engine, so the column collation wins.
        Sql.Append("JSON_UNQUOTE(JSON_QUOTE(CONVERT(FROM_BASE64(");
        Visit(value);
        Sql.Append(") USING utf8mb4)))");
    }

    private static IReadOnlyList<SqlExpression> GetRequiredArguments(
        SqlFunctionExpression expression,
        int expectedCount
    )
    {
        var arguments = expression.Arguments;

        if (arguments is null
            || arguments.Count != expectedCount)
        {
            throw new InvalidOperationException($"The {expression.Name} sentinel requires {expectedCount} arguments.");
        }

        return arguments;
    }

    private void EmitSubstring(
        SqlExpression expression,
        int start,
        int length
    )
    {
        Sql.Append("SUBSTRING(");
        Visit(expression);
        Sql.Append(", ");
        Sql.Append(start.ToString(CultureInfo.InvariantCulture));
        Sql.Append(", ");
        Sql.Append(length.ToString(CultureInfo.InvariantCulture));
        Sql.Append(")");
    }

    /// <summary>
    /// Emits a signed, range-preserving <see cref="TimeSpan" /> value as
    /// 100-nanosecond ticks.
    /// </summary>
    /// <remarks>
    /// <c>TIMESTAMPDIFF(MICROSECOND, start, end)</c> returns <c>end - start</c>
    /// as an integer on both engines. Multiplying by ten converts microseconds
    /// to .NET ticks. Sources:
    /// <see href="https://dev.mysql.com/doc/refman/8.4/en/date-and-time-functions.html#function_timestampdiff">
    /// MySQL TIMESTAMPDIFF</see> and
    /// <see href="https://mariadb.com/docs/server/reference/sql-functions/date-time-functions/timestampdiff">
    /// MariaDB TIMESTAMPDIFF</see>.
    /// </remarks>
    private void EmitDateTimeDifferenceTicks(
        SqlFunctionExpression expression
    )
    {
        var arguments = GetRequiredArguments(expression, 2);

        Sql.Append("(TIMESTAMPDIFF(MICROSECOND, ");
        Visit(arguments[0]);
        Sql.Append(", ");
        Visit(arguments[1]);
        Sql.Append(") * 10)");
    }

    /// <summary>
    /// Emits <c>DATE_ADD(arg0, INTERVAL arg1 UNIT)</c> for the parametrized-interval
    /// translation path. The interval keyword sits between the comma and the value, so
    /// the standard function-arguments comma-separator path cannot express the shape;
    /// the sentinel-function-name pattern lets the translator stay inside the
    /// SqlExpression tree and lets this writer hand-roll the syntax.
    /// </summary>
    private void EmitDateAdd(
        SqlFunctionExpression expression,
        MySqlIntervalUnit intervalUnit
    )
    {
        var arguments = expression.Arguments
            ?? throw new InvalidOperationException($"Sentinel function '{expression.Name}' must carry arguments.");

        Sql.Append("DATE_ADD(");
        Visit(arguments[0]);
        Sql.Append(", INTERVAL ");
        Visit(arguments[1]);
        Sql.Append(" ");
        Sql.Append(MySqlSentinelContract.GetIntervalSql(intervalUnit));
        Sql.Append(")");
    }
}
