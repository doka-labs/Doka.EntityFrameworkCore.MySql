namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlQuerySqlGenerator
{
    /// <summary>
    /// Produces the provider's sortable DateTimeOffset text shape, including the
    /// current session offset for <see cref="DateTimeOffset.Now" />.
    /// </summary>
    private void EmitDateTimeOffsetNow(
        bool utc
    )
    {
        Sql.Append("CONCAT(DATE_FORMAT(");
        Sql.Append(
            utc
                ? "UTC_TIMESTAMP(6)"
                : "NOW(6)");

        Sql.Append(", '%Y-%m-%d %H:%i:%s.%f'), '0', ");

        if (utc)
        {
            Sql.Append("'+00:00')");
            return;
        }

        Sql.Append("CASE WHEN TIMEDIFF(NOW(), UTC_TIMESTAMP()) < 0 ");
        Sql.Append("THEN TIME_FORMAT(TIMEDIFF(NOW(), UTC_TIMESTAMP()), '%H:%i') ");
        Sql.Append("ELSE CONCAT('+', TIME_FORMAT(TIMEDIFF(NOW(), UTC_TIMESTAMP()), '%H:%i')) END)");
    }

    /// <summary>
    /// Subtracts a native <c>TIME</c> value from the local timestamp portion of
    /// the provider's sortable <see cref="DateTimeOffset" /> text and retains its
    /// seventh fractional digit and offset.
    /// </summary>
    private void EmitDateTimeOffsetSubtractTimeSpan(
        SqlFunctionExpression expression
    )
    {
        var arguments = GetRequiredArguments(expression, 2);

        Sql.Append("CONCAT(DATE_FORMAT(SUBTIME(STR_TO_DATE(LEFT(");
        Visit(arguments[0]);
        Sql.Append(", 26), '%Y-%m-%d %H:%i:%s.%f'), ");
        Visit(arguments[1]);
        Sql.Append("), '%Y-%m-%d %H:%i:%s.%f'), SUBSTRING(");
        Visit(arguments[0]);
        Sql.Append(", 27, 1), RIGHT(");
        Visit(arguments[0]);
        Sql.Append(", 6))");
    }
}
