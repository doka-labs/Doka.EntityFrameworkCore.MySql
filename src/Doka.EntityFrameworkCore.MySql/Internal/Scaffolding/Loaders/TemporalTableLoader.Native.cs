namespace Doka.EntityFrameworkCore.MySql;

internal static partial class TemporalTableLoader
{
    private static void LoadNativeMariaDbMetadata(
        ScaffoldingPipelineContext context
    )
    {
        var temporalTables = context
            .TableLookup
            .Values
            .Where(table => table.FindAnnotation(MySqlAnnotationNames.TemporalSourceIsTemporal)
                ?.Value is true)
            .ToArray();

        if (temporalTables.Length == 0)
        {
            return;
        }

        var periodColumns = context.Profile.Engine.Has(EngineCapability.TemporalPeriodCatalog)
            ? LoadCatalogPeriodColumns(context)
            : LoadColumnExpressionPeriodColumns(temporalTables);

        ApplyNativePeriodColumns(temporalTables, periodColumns);
    }

    private static Dictionary<string, NativePeriodColumns> LoadCatalogPeriodColumns(
        ScaffoldingPipelineContext context
    )
    {
        using var command = context.Connection.CreateCommand();
        command.CommandText = """
        SELECT
            TABLE_NAME,
            COLUMN_NAME,
            IS_SYSTEM_TIME_PERIOD_START,
            IS_SYSTEM_TIME_PERIOD_END
        FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND (IS_SYSTEM_TIME_PERIOD_START = 'YES'
               OR IS_SYSTEM_TIME_PERIOD_END = 'YES')
        ORDER BY TABLE_NAME, ORDINAL_POSITION;
        """;

        using var reader = command.ExecuteReader();
        var periodColumns = new Dictionary<string, NativePeriodColumns>(StringComparer.Ordinal);

        while (reader.Read())
        {
            var tableName = reader.GetString(0);

            if (!context.TableLookup.ContainsKey(tableName))
            {
                continue;
            }

            if (!periodColumns.TryGetValue(tableName, out var columns))
            {
                columns = new NativePeriodColumns();
                periodColumns[tableName] = columns;
            }

            var columnName = reader.GetString(1);

            if (string.Equals(reader.GetString(2), "YES", StringComparison.OrdinalIgnoreCase))
            {
                columns.StartColumns.Add(columnName);
            }

            if (string.Equals(reader.GetString(3), "YES", StringComparison.OrdinalIgnoreCase))
            {
                columns.EndColumns.Add(columnName);
            }
        }

        return periodColumns;
    }

    private static Dictionary<string, NativePeriodColumns> LoadColumnExpressionPeriodColumns(
        IEnumerable<DatabaseTable> temporalTables
    )
    {
        var periodColumns = new Dictionary<string, NativePeriodColumns>(StringComparer.Ordinal);

        // MariaDB exposed ROW START/ROW END through GENERATION_EXPRESSION
        // before the dedicated period catalogs arrived in 11.4. The values are
        // engine metadata, so this fallback remains independent of user naming.
        foreach (var table in temporalTables)
        {
            var columns = new NativePeriodColumns();

            foreach (var column in table.Columns)
            {
                var expression = column.ComputedColumnSql?.Trim();

                if (string.Equals(expression, "ROW START", StringComparison.OrdinalIgnoreCase))
                {
                    columns.StartColumns.Add(column.Name);
                }
                else if (string.Equals(expression, "ROW END", StringComparison.OrdinalIgnoreCase))
                {
                    columns.EndColumns.Add(column.Name);
                }
            }

            periodColumns[table.Name] = columns;
        }

        return periodColumns;
    }

    private static void ApplyNativePeriodColumns(
        IEnumerable<DatabaseTable> temporalTables,
        IReadOnlyDictionary<string, NativePeriodColumns> periodColumns
    )
    {
        foreach (var table in temporalTables)
        {
            if (!periodColumns.TryGetValue(table.Name, out var columns)
                || columns.StartColumns.Count != 1
                || columns.EndColumns.Count != 1
                || string.Equals(columns.StartColumns[0], columns.EndColumns[0], StringComparison.Ordinal)
                || table.Columns.All(column => !string.Equals(
                    column.Name,
                    columns.StartColumns[0],
                    StringComparison.Ordinal))
                || table.Columns.All(column => !string.Equals(
                    column.Name,
                    columns.EndColumns[0],
                    StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(
                    $"Native MariaDB temporal table '{table.Name}' does not expose exactly one valid "
                    + "system-time period start and end column.");
            }

            table.SetAnnotation(MySqlAnnotationNames.TemporalSourcePeriodStartColumn, columns.StartColumns[0]);
            table.SetAnnotation(MySqlAnnotationNames.TemporalSourcePeriodEndColumn, columns.EndColumns[0]);
        }
    }

    private sealed class NativePeriodColumns
    {
        public List<string> StartColumns { get; } = [];

        public List<string> EndColumns { get; } = [];
    }
}
