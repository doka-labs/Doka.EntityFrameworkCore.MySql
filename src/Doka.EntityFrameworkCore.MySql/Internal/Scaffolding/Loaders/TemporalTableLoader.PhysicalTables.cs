namespace Doka.EntityFrameworkCore.MySql;

internal static partial class TemporalTableLoader
{
    private static Dictionary<(string DatabaseName, string TableName), PhysicalTableMetadata> LoadPhysicalTables(
        ScaffoldingPipelineContext context,
        IReadOnlyList<EmulationCandidate> candidates
    )
    {
        var identities = GetCandidateIdentities(candidates);

        using var command = context.Connection.CreateCommand();
        var sql = new StringBuilder(
            """
            SELECT
                TABLE_SCHEMA,
                TABLE_NAME,
                ENGINE,
                TABLE_TYPE
            FROM information_schema.TABLES
            WHERE
            """);

        AppendIdentityPredicate(sql, command, identities);
        sql.Append(" ORDER BY TABLE_SCHEMA, TABLE_NAME;");
        command.CommandText = sql.ToString();

        using var reader = command.ExecuteReader();
        var tables = new Dictionary<(string DatabaseName, string TableName), PhysicalTableMetadata>();

        while (reader.Read())
        {
            var identity = (reader.GetString(0), reader.GetString(1));
            tables[identity] = new PhysicalTableMetadata(
                reader.IsDBNull(2)
                    ? null
                    : reader.GetString(2),
                reader.GetString(3));
        }

        return tables;
    }

    private static Dictionary<(string DatabaseName, string TableName), List<PhysicalColumnMetadata>>
        LoadPhysicalColumns(
            ScaffoldingPipelineContext context,
            IReadOnlyList<EmulationCandidate> candidates
        )
    {
        var identities = GetCandidateIdentities(candidates);

        using var command = context.Connection.CreateCommand();
        var sql = new StringBuilder(
            """
            SELECT
                TABLE_SCHEMA,
                TABLE_NAME,
                COLUMN_NAME,
                COLUMN_TYPE,
                IS_NULLABLE,
                EXTRA,
                GENERATION_EXPRESSION
            FROM information_schema.COLUMNS
            WHERE
            """);

        AppendIdentityPredicate(sql, command, identities);
        sql.Append(" ORDER BY TABLE_SCHEMA, TABLE_NAME, ORDINAL_POSITION;");
        command.CommandText = sql.ToString();

        using var reader = command.ExecuteReader();
        var columns = new Dictionary<(string DatabaseName, string TableName), List<PhysicalColumnMetadata>>();

        while (reader.Read())
        {
            var identity = (reader.GetString(0), reader.GetString(1));

            if (!columns.TryGetValue(identity, out var tableColumns))
            {
                tableColumns = [];
                columns[identity] = tableColumns;
            }

            tableColumns.Add(
                new PhysicalColumnMetadata(
                    reader.GetString(2),
                    reader.GetString(3),
                    string.Equals(reader.GetString(4), "YES", StringComparison.OrdinalIgnoreCase),
                    reader.IsDBNull(5)
                        ? null
                        : reader.GetString(5),
                    reader.IsDBNull(6)
                        ? null
                        : reader.GetString(6)));
        }

        return columns;
    }

    private static bool HasValidPhysicalContract(
        ScaffoldingPipelineContext context,
        EmulationCandidate candidate,
        IReadOnlyDictionary<(string DatabaseName, string TableName), PhysicalTableMetadata> tables,
        IReadOnlyDictionary<(string DatabaseName, string TableName), List<PhysicalColumnMetadata>> columns
    )
    {
        if (!tables.TryGetValue(candidate.SourceIdentity, out var sourceTable)
            || !tables.TryGetValue(candidate.HistoryIdentity, out var historyTable)
            || !string.Equals(sourceTable.Engine, "InnoDB", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(historyTable.Engine, "InnoDB", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(sourceTable.TableType, "BASE TABLE", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(historyTable.TableType, "BASE TABLE", StringComparison.OrdinalIgnoreCase)
            || !columns.TryGetValue(candidate.SourceIdentity, out var sourceColumns)
            || !columns.TryGetValue(candidate.HistoryIdentity, out var historyColumns)
            || sourceColumns.Count == 0
            || sourceColumns.Count != historyColumns.Count)
        {
            return false;
        }

        for (var index = 0; index < sourceColumns.Count; index++)
        {
            var sourceColumn = sourceColumns[index];
            var historyColumn = historyColumns[index];

            if (!string.Equals(sourceColumn.Name, historyColumn.Name, StringComparison.Ordinal)
                || !string.Equals(sourceColumn.ColumnType, historyColumn.ColumnType, StringComparison.OrdinalIgnoreCase)
                || sourceColumn.IsNullable != historyColumn.IsNullable
                || !string.Equals(
                    sourceColumn.GenerationExpression,
                    historyColumn.GenerationExpression,
                    StringComparison.Ordinal)
                || !HaveEquivalentGenerationKinds(sourceColumn.Extra, historyColumn.Extra))
            {
                return false;
            }
        }

        return IsValidPeriodColumn(sourceColumns, candidate.Marker.PeriodStartColumn)
            && IsValidPeriodColumn(sourceColumns, candidate.Marker.PeriodEndColumn)
            && !context.TemporalHistoryTables.Contains(candidate.SourceIdentity);
    }

    private static bool IsValidPeriodColumn(
        IReadOnlyList<PhysicalColumnMetadata> columns,
        string columnName
    ) => columns.FirstOrDefault(candidate => string.Equals(candidate.Name, columnName, StringComparison.Ordinal)) is
            { } column
        && string.Equals(column.ColumnType, "datetime(6)", StringComparison.OrdinalIgnoreCase)
        && !column.IsNullable
        && string.IsNullOrWhiteSpace(column.GenerationExpression);

    private static bool HaveEquivalentGenerationKinds(
        string? sourceExtra,
        string? historyExtra
    ) => ContainsGenerationKind(sourceExtra, "VIRTUAL GENERATED")
        == ContainsGenerationKind(historyExtra, "VIRTUAL GENERATED")
        && ContainsGenerationKind(sourceExtra, "STORED GENERATED")
        == ContainsGenerationKind(historyExtra, "STORED GENERATED");

    private static bool ContainsGenerationKind(
        string? extra,
        string generationKind
    ) => extra?.Contains(generationKind, StringComparison.OrdinalIgnoreCase) == true;

    private sealed record PhysicalTableMetadata(
        string? Engine,
        string TableType
    );

    private sealed record PhysicalColumnMetadata(
        string Name,
        string ColumnType,
        bool IsNullable,
        string? Extra,
        string? GenerationExpression
    );
}
