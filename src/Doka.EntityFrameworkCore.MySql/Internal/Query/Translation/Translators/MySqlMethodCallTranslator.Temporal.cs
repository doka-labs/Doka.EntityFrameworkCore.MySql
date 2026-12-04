namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMethodCallTranslator
{
    /// <summary>Translates date and time arithmetic; returns <see langword="null" /> for any other method.</summary>
    private SqlExpression? TranslateTemporalArithmetic(
        SqlExpression? instance,
        MethodInfo method,
        IReadOnlyList<SqlExpression> arguments
    )
    {
        // DateTime methods -> DATE_ADD with INTERVAL.
        if (instance is not null)
        {
            if (method == s_dateTimeAddYearsMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Year);
            }

            if (method == s_dateTimeAddMonthsMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Month);
            }

            if (method == s_dateTimeAddDaysMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Day);
            }

            if (method == s_dateTimeAddHoursMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Hour);
            }

            if (method == s_dateTimeAddMinutesMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Minute);
            }

            if (method == s_dateTimeAddSecondsMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Second);
            }

            // DateOnly methods -> DATE_ADD with INTERVAL.
            if (method == s_dateOnlyAddDaysMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Day);
            }

            if (method == s_dateOnlyAddMonthsMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Month);
            }

            if (method == s_dateOnlyAddYearsMethod)
            {
                return TranslateDateAdd(instance, arguments[0], MySqlIntervalUnit.Year);
            }

            // TimeOnly methods -> ADDTIME.
            if (method == s_timeOnlyAddHoursMethod)
            {
                return TranslateTimeOnlyAdd(instance, arguments[0], MySqlIntervalUnit.Hour);
            }

            if (method == s_timeOnlyAddMinutesMethod)
            {
                return TranslateTimeOnlyAdd(instance, arguments[0], MySqlIntervalUnit.Minute);
            }

            if (method == s_timeOnlyAddMethod)
            {
                return TranslateAddTime(instance, arguments[0]);
            }
        }

        return null;
    }

    /// <summary>
    /// Translates DateTime.AddX(n) to the MySQL DATE_ADD function with INTERVAL syntax.
    /// Both constant and parametrized intervals route through the typed sentinel
    /// contract. The SQL generator emits <c>DATE_ADD(arg0, INTERVAL arg1 UNIT)</c>
    /// so a parametrized interval keeps its server-side evaluation path instead of
    /// falling back to client-side enumeration.
    /// </summary>
    private SqlExpression TranslateDateAdd(
        SqlExpression instance,
        SqlExpression interval,
        MySqlIntervalUnit intervalUnit
    ) => _sqlExpressionFactory.Function(
        MySqlSentinelContract.GetName(MySqlSentinelKind.DateAdd, intervalUnit),
        [
            instance,
            interval,
        ],
        nullable: true,
        argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
        instance.Type,
        instance.TypeMapping);

    /// <summary>
    /// Translates TimeOnly.AddHours / AddMinutes / AddSeconds to MySQL DATE_ADD with the
    /// INTERVAL keyword. Both constant and parametrized intervals route through the
    /// typed sentinel contract before the SQL generator emits
    /// <c>DATE_ADD(arg0, INTERVAL arg1 UNIT)</c>.
    /// </summary>
    private SqlExpression TranslateTimeOnlyAdd(
        SqlExpression instance,
        SqlExpression interval,
        MySqlIntervalUnit intervalUnit
    ) => _sqlExpressionFactory.Function(
        MySqlSentinelContract.GetName(MySqlSentinelKind.TimeAdd, intervalUnit),
        [
            instance,
            interval,
        ],
        nullable: true,
        argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
        instance.Type,
        instance.TypeMapping);

    /// <summary>
    /// Translates TimeOnly.Add(TimeSpan) to MySQL ADDTIME(time, timespan).
    /// </summary>
    private SqlExpression TranslateAddTime(
        SqlExpression instance,
        SqlExpression timeSpanArgument
    )
    {
        return _sqlExpressionFactory.Function(
            "ADDTIME",
            [
                instance,
                timeSpanArgument,
            ],
            nullable: true,
            argumentsPropagateNullability: s_roundTwoArgumentNullPropagation,
            instance.Type,
            instance.TypeMapping);
    }
}
