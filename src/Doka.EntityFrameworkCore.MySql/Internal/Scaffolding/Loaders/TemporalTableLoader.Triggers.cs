namespace Doka.EntityFrameworkCore.MySql;

internal static partial class TemporalTableLoader
{
    private static Dictionary<string, List<TriggerMetadata>> LoadMarkedTriggers(
        ScaffoldingPipelineContext context
    )
    {
        using var command = context.Connection.CreateCommand();
        var sql = new StringBuilder(
            """
            SELECT
                TRIGGER_NAME,
                EVENT_MANIPULATION,
                EVENT_OBJECT_TABLE,
                ACTION_TIMING,
                ACTION_STATEMENT
            FROM information_schema.TRIGGERS
            WHERE TRIGGER_SCHEMA = DATABASE()
            """);

        ScaffoldingHelpers.AppendTableNameFilter(sql, command, context.TableFilter, "EVENT_OBJECT_TABLE");
        sql.Append(" ORDER BY EVENT_OBJECT_TABLE, EVENT_MANIPULATION, TRIGGER_NAME;");
        command.CommandText = sql.ToString();

        using var reader = command.ExecuteReader();
        var triggerGroups = new Dictionary<string, List<TriggerMetadata>>(StringComparer.Ordinal);

        while (reader.Read())
        {
            var actionStatement = reader.GetString(4);

            if (!MySqlTemporalMetadata.TryParseEmulationMarker(actionStatement, out var marker))
            {
                continue;
            }

            var tableName = reader.GetString(2);

            if (!triggerGroups.TryGetValue(tableName, out var triggers))
            {
                triggers = [];
                triggerGroups[tableName] = triggers;
            }

            triggers.Add(
                new TriggerMetadata(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(3),
                    actionStatement,
                    marker));
        }

        return triggerGroups;
    }

    private static bool TryCreateCandidate(
        ScaffoldingPipelineContext context,
        DatabaseTable table,
        IReadOnlyList<TriggerMetadata> triggers,
        [NotNullWhen(true)] out EmulationCandidate? candidate
    )
    {
        candidate = null;

        if (triggers.Count != 3
            || triggers
                .Select(trigger => trigger.Marker)
                .Distinct()
                .Count()
            != 1)
        {
            return false;
        }

        var marker = triggers[0].Marker;
        var eventNames = new[] { "INSERT", "UPDATE", "DELETE" };

        foreach (var eventName in eventNames)
        {
            var matchingTriggers = triggers
                .Where(trigger => string.Equals(trigger.EventName, eventName, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (matchingTriggers.Length != 1)
            {
                return false;
            }

            var trigger = matchingTriggers[0];
            var expectedTriggerName = MySqlTemporalMetadata.CreateTriggerName(
                table.Schema,
                table.Name,
                eventName.ToLowerInvariant());

            if (!string.Equals(trigger.Timing, "BEFORE", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(trigger.Name, expectedTriggerName, StringComparison.Ordinal)
                || !HasExpectedTriggerBody(table, marker, eventName, trigger.ActionStatement))
            {
                return false;
            }
        }

        var historyDatabaseName = marker.HistorySchema ?? context.DatabaseName;

        candidate = new EmulationCandidate(
            table,
            marker,
            (context.DatabaseName, table.Name),
            (historyDatabaseName, marker.HistoryTable));

        return true;
    }

    private static bool HasExpectedTriggerBody(
        DatabaseTable table,
        MySqlTemporalEmulationMarker marker,
        string eventName,
        string actionStatement
    )
    {
        var expected = new StringBuilder()
            .Append("BEGIN ")
            .Append("/* ")
            .Append(
                MySqlTemporalMetadata.CreateEmulationMarker(
                    marker.HistorySchema,
                    marker.HistoryTable,
                    marker.PeriodStartColumn,
                    marker.PeriodEndColumn))
            .Append(" */ ");

        if (string.Equals(eventName, "INSERT", StringComparison.OrdinalIgnoreCase))
        {
            AppendSetNewPeriod(expected, marker, "UTC_TIMESTAMP(6)");
        }
        else
        {
            expected
                .Append("DECLARE __doka_temporal_timestamp datetime(6); ")
                .Append("SET __doka_temporal_timestamp = UTC_TIMESTAMP(6); ");

            AppendHistoryInsert(expected, table, marker);

            if (string.Equals(eventName, "UPDATE", StringComparison.OrdinalIgnoreCase))
            {
                AppendSetNewPeriod(expected, marker, "__doka_temporal_timestamp");
            }
        }

        expected.Append("END");

        return string.Equals(
            NormalizeSql(actionStatement),
            NormalizeSql(expected.ToString()),
            StringComparison.OrdinalIgnoreCase);
    }

    private static void AppendHistoryInsert(
        StringBuilder sql,
        DatabaseTable table,
        MySqlTemporalEmulationMarker marker
    )
    {
        var columns = table
            .Columns
            .Where(column => string.IsNullOrWhiteSpace(column.ComputedColumnSql))
            .Select(column => column.Name)
            .ToArray();

        sql
            .Append("INSERT INTO ")
            .Append(DelimitIdentifier(marker.HistoryTable, marker.HistorySchema))
            .Append(" (")
            .AppendJoin(", ", columns.Select(DelimitIdentifier))
            .Append(") VALUES (");

        for (var index = 0; index < columns.Length; index++)
        {
            if (index > 0)
            {
                sql.Append(", ");
            }

            var columnName = columns[index];

            if (string.Equals(columnName, marker.PeriodEndColumn, StringComparison.Ordinal))
            {
                sql.Append("__doka_temporal_timestamp");
            }
            else
            {
                sql
                    .Append("OLD.")
                    .Append(DelimitIdentifier(columnName));
            }
        }

        sql.Append("); ");
    }

    private static void AppendSetNewPeriod(
        StringBuilder sql,
        MySqlTemporalEmulationMarker marker,
        string timestampExpression
    ) => sql
        .Append("SET NEW.")
        .Append(DelimitIdentifier(marker.PeriodStartColumn))
        .Append(" = ")
        .Append(timestampExpression)
        .Append("; SET NEW.")
        .Append(DelimitIdentifier(marker.PeriodEndColumn))
        .Append(" = '")
        .Append(TemporalInfinity)
        .Append("'; ");

    private static string NormalizeSql(
        string sql
    )
    {
        // Collapse formatting whitespace only outside identifiers and string literals. A
        // regular expression would also alter meaningful whitespace or escaped delimiters
        // inside the trigger SQL that this strict reverse-engineering contract compares.
        var normalized = new StringBuilder(sql.Length);
        var inQuotedIdentifier = false;
        var inStringLiteral = false;
        var pendingWhitespace = false;

        for (var index = 0; index < sql.Length; index++)
        {
            var character = sql[index];

            if (!inQuotedIdentifier
                && !inStringLiteral
                && char.IsWhiteSpace(character))
            {
                pendingWhitespace = normalized.Length > 0;
                continue;
            }

            if (pendingWhitespace)
            {
                normalized.Append(' ');
                pendingWhitespace = false;
            }

            normalized.Append(character);

            if (character == '`'
                && !inStringLiteral)
            {
                if (inQuotedIdentifier
                    && index + 1 < sql.Length
                    && sql[index + 1] == '`')
                {
                    normalized.Append(sql[++index]);
                    continue;
                }

                inQuotedIdentifier = !inQuotedIdentifier;
            }
            else if (character == '\''
                && !inQuotedIdentifier)
            {
                if (inStringLiteral
                    && index + 1 < sql.Length
                    && sql[index + 1] == '\'')
                {
                    normalized.Append(sql[++index]);
                    continue;
                }

                inStringLiteral = !inStringLiteral;
            }
        }

        return normalized
            .ToString()
            .Trim()
            .TrimEnd(';');
    }

    private sealed record TriggerMetadata(
        string Name,
        string EventName,
        string Timing,
        string ActionStatement,
        MySqlTemporalEmulationMarker Marker
    );
}
