namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    private void EmitTimeSpanJsonDecode(
        SqlExpression value
    )
    {
        // TIME() extracts a time-of-day and rejects elapsed-hour values above
        // 23. CAST(... AS TIME(6)) preserves MySQL's full elapsed-time range.
        Sql.Append("CAST(CASE WHEN ");
        EmitTimeSpanSeparatorCount(value);
        Sql.Append(" = 3 THEN CONCAT(CASE WHEN CAST(");
        EmitTimeSpanDayText(value);
        Sql.Append(" AS SIGNED) < 0 THEN '-' ELSE '' END, ABS(CAST(");
        EmitTimeSpanDayText(value);
        Sql.Append(" AS SIGNED)) * 24 + CAST(");
        EmitTimeSpanHourText(value);
        Sql.Append(" AS SIGNED), ");
        EmitTimeSpanTimeSuffix(value);
        Sql.Append(") ELSE ");
        Visit(value);
        Sql.Append(" END AS TIME(6))");
    }

    private void EmitTimeSpanSeparatorCount(
        SqlExpression value
    )
    {
        Sql.Append("(LENGTH(");
        Visit(value);
        Sql.Append(") - LENGTH(REPLACE(");
        Visit(value);
        Sql.Append(", ':', '')))");
    }

    private void EmitTimeSpanDayText(
        SqlExpression value
    )
    {
        Sql.Append("SUBSTRING_INDEX(");
        Visit(value);
        Sql.Append(", ':', 1)");
    }

    private void EmitTimeSpanHourText(
        SqlExpression value
    )
    {
        Sql.Append("SUBSTRING_INDEX(");
        EmitTimeSpanTimeText(value);
        Sql.Append(", ':', 1)");
    }

    private void EmitTimeSpanTimeText(
        SqlExpression value
    )
    {
        Sql.Append("SUBSTRING(");
        Visit(value);
        Sql.Append(", LOCATE(':', ");
        Visit(value);
        Sql.Append(") + 1)");
    }

    private void EmitTimeSpanTimeSuffix(
        SqlExpression value
    )
    {
        Sql.Append("SUBSTRING(");
        EmitTimeSpanTimeText(value);
        Sql.Append(", LOCATE(':', ");
        EmitTimeSpanTimeText(value);
        Sql.Append("))");
    }

    private void EmitTimeDifferenceTicks(
        SqlFunctionExpression expression
    )
    {
        var arguments = GetRequiredArguments(expression, 2);

        Sql.Append("CAST((TIMESTAMPDIFF(MICROSECOND, TIMESTAMP('2000-01-01', ");
        Visit(arguments[1]);
        Sql.Append("), TIMESTAMP('2000-01-01', ");
        Visit(arguments[0]);
        Sql.Append(")) * 10) AS SIGNED)");
    }

    private void EmitTimeOfDayTicks(
        SqlFunctionExpression expression
    )
    {
        var arguments = GetRequiredArguments(expression, 1);

        Sql.Append("CAST((TIMESTAMPDIFF(MICROSECOND, DATE(");
        Visit(arguments[0]);
        Sql.Append("), ");
        Visit(arguments[0]);
        Sql.Append(") * 10) AS SIGNED)");
    }
}
