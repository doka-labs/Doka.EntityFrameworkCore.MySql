namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Reconstructs the provider temporal contract from engine-owned metadata. MariaDB
/// exposes native system-versioned tables and period-column flags directly. MySQL
/// emulation is recognized only when the complete provider trigger trio, marker,
/// transactional table engines, and current/history column shapes agree. Anything
/// incomplete or modified remains an ordinary table instead of being guessed temporal.
/// </summary>
internal static partial class TemporalTableLoader
{
    private const string TemporalInfinity = "9999-12-31 23:59:59.999999";

    public static void Load(
        ScaffoldingPipelineContext context
    )
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Profile.GetSupport(ProviderCapability.TemporalTables) == ProviderSupportStatus.Native)
        {
            LoadNativeMariaDbMetadata(context);
            return;
        }

        if (context.Profile.GetSupport(ProviderCapability.TemporalTables) == ProviderSupportStatus.Emulated)
        {
            LoadMySqlEmulationMetadata(context);
        }
    }

    private static void LoadMySqlEmulationMetadata(
        ScaffoldingPipelineContext context
    )
    {
        var triggerGroups = LoadMarkedTriggers(context);

        if (triggerGroups.Count == 0)
        {
            return;
        }

        List<EmulationCandidate> candidates = [];

        foreach (var (tableName, triggers) in triggerGroups)
        {
            if (!context.TableLookup.TryGetValue(tableName, out var table)
                || table is DatabaseView
                || !TryCreateCandidate(context, table, triggers, out var candidate))
            {
                continue;
            }

            candidates.Add(candidate);
        }

        if (candidates.Count == 0)
        {
            return;
        }

        var tableMetadata = LoadPhysicalTables(context, candidates);
        var columnMetadata = LoadPhysicalColumns(context, candidates);

        // WHY: Apply annotations and remove history tables only after each candidate passes its physical checks.
        // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
        foreach (var candidate in candidates)
        {
            if (!HasValidPhysicalContract(context, candidate, tableMetadata, columnMetadata))
            {
                continue;
            }

            ApplyEmulationAnnotations(candidate);
            RemoveHistoryTable(context, candidate.HistoryIdentity);
        }
    }

    private static void ApplyEmulationAnnotations(
        EmulationCandidate candidate
    )
    {
        candidate.Table.SetAnnotation(MySqlAnnotationNames.TemporalSourceIsTemporal, true);
        candidate.Table.SetAnnotation(MySqlAnnotationNames.TemporalSourceHistoryTable, candidate.Marker.HistoryTable);
        candidate.Table.SetAnnotation(MySqlAnnotationNames.TemporalSourceHistorySchema, candidate.Marker.HistorySchema);
        candidate.Table.SetAnnotation(
            MySqlAnnotationNames.TemporalSourcePeriodStartColumn,
            candidate.Marker.PeriodStartColumn);

        candidate.Table.SetAnnotation(
            MySqlAnnotationNames.TemporalSourcePeriodEndColumn,
            candidate.Marker.PeriodEndColumn);
    }

    private static void RemoveHistoryTable(
        ScaffoldingPipelineContext context,
        (string DatabaseName, string TableName) historyIdentity
    )
    {
        context.TemporalHistoryTables.Add(historyIdentity);

        if (context.DatabaseTables.Remove(historyIdentity, out var historyTable))
        {
            context.DatabaseModel.Tables.Remove(historyTable);
        }

        if (string.Equals(historyIdentity.DatabaseName, context.DatabaseName, StringComparison.Ordinal))
        {
            context.TableLookup.Remove(historyIdentity.TableName);

            foreach (var key in context
                .Columns
                .Keys
                .Where(key => string.Equals(
                    key.TableName,
                    historyIdentity.TableName,
                    StringComparison.Ordinal))
                .ToArray())
            {
                context.Columns.Remove(key);
            }
        }

        foreach (var key in context
            .DatabaseColumns
            .Keys
            .Where(key =>
                string.Equals(key.DatabaseName, historyIdentity.DatabaseName, StringComparison.Ordinal)
                && string.Equals(key.TableName, historyIdentity.TableName, StringComparison.Ordinal))
            .ToArray())
        {
            context.DatabaseColumns.Remove(key);
        }
    }

    private static (string DatabaseName, string TableName)[] GetCandidateIdentities(
        IEnumerable<EmulationCandidate> candidates
    ) => candidates
        .SelectMany(candidate => new[] { candidate.SourceIdentity, candidate.HistoryIdentity })
        .Distinct()

        // WHY: Materialize the distinct identities once for the physical metadata lookup.
        // ReSharper disable once UseCollectionExpression
        .ToArray();

    private static void AppendIdentityPredicate(
        StringBuilder sql,
        DbCommand command,
        (string DatabaseName, string TableName)[] identities
    )
    {
        sql.Append('(');

        for (var index = 0; index < identities.Length; index++)
        {
            if (index > 0)
            {
                sql.Append(" OR ");
            }

            var schemaParameterName = $"@temporal_schema_{index}";
            var tableParameterName = $"@temporal_table_{index}";

            sql
                .Append("(TABLE_SCHEMA = ")
                .Append(schemaParameterName)
                .Append(" AND TABLE_NAME = ")
                .Append(tableParameterName)
                .Append(')');

            AddParameter(command, schemaParameterName, identities[index].DatabaseName);
            AddParameter(command, tableParameterName, identities[index].TableName);
        }

        sql.Append(')');
    }

    private static void AddParameter(
        DbCommand command,
        string name,
        string value
    )
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private static string DelimitIdentifier(
        string identifier
    ) => "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";

    private static string DelimitIdentifier(
        string identifier,
        string? schema
    ) => string.IsNullOrWhiteSpace(schema)
        ? DelimitIdentifier(identifier)
        : DelimitIdentifier(schema) + "." + DelimitIdentifier(identifier);

    private sealed record EmulationCandidate(
        DatabaseTable Table,
        MySqlTemporalEmulationMarker Marker,
        (string DatabaseName, string TableName) SourceIdentity,
        (string DatabaseName, string TableName) HistoryIdentity
    );
}
