namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMigrationsSqlGenerator
{
    private static string[] GetTemporalTriggerColumns(
        IEnumerable<AddColumnOperation> columns
    ) => columns

        // MySQL prohibits OLD and NEW references to generated columns. The
        // history table recomputes them from the copied historical base values.
        .Where(column => string.IsNullOrWhiteSpace(column.ComputedColumnSql))
        .Select(column => column.Name)

        // WHY: Materialize the filtered trigger-column names once for the generated trigger definitions.
        // ReSharper disable once UseCollectionExpression
        .ToArray();

    private static string[] GetTemporalTriggerColumns(
        IEnumerable<IColumn> columns
    ) => columns
        .Where(column => string.IsNullOrWhiteSpace(column.ComputedColumnSql))
        .Select(column => column.Name)

        // WHY: Materialize the filtered mapped-column names once for the generated trigger definitions.
        // ReSharper disable once UseCollectionExpression
        .ToArray();

    private static ITable GetRequiredTemporalTable(
        IModel? model,
        string tableName,
        string? schema
    ) => model
            ?.GetRelationalModel()
            .FindTable(tableName, schema)
        ?? throw new InvalidOperationException(
            $"Could not resolve temporal table '{tableName}' from the target relational model.");

    private void AppendTemporalTriggersFromModel(
        string tableName,
        string? schema,
        IModel? model,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        var table = GetRequiredTemporalTable(model, tableName, schema);
        AppendTemporalTriggers(tableName, schema, GetTemporalTriggerColumns(table.Columns), contract, builder);
    }

    private void AppendDropTemporalTriggers(
        string tableName,
        string? schema,
        MigrationCommandListBuilder builder
    )
    {
        AppendDropTemporalTrigger(tableName, schema, TemporalTriggerEvent.Insert, builder);
        AppendDropTemporalTrigger(tableName, schema, TemporalTriggerEvent.Update, builder);
        AppendDropTemporalTrigger(tableName, schema, TemporalTriggerEvent.Delete, builder);
    }

    private void AppendDropTemporalTrigger(
        string tableName,
        string? schema,
        TemporalTriggerEvent triggerEvent,
        MigrationCommandListBuilder builder
    )
    {
        var triggerName = MySqlTemporalMetadata.CreateTriggerName(
            schema,
            tableName,
            triggerEvent
                .ToString()
                .ToLowerInvariant());

        builder
            .Append("DROP TRIGGER IF EXISTS ")
            .Append(DelimitMigrationIdentifier(triggerName, schema))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    private void AppendTemporalTriggers(
        string tableName,
        string? schema,
        IReadOnlyList<string> columns,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        AppendTemporalTrigger(tableName, schema, columns, contract, TemporalTriggerEvent.Insert, builder);
        AppendTemporalTrigger(tableName, schema, columns, contract, TemporalTriggerEvent.Update, builder);
        AppendTemporalTrigger(tableName, schema, columns, contract, TemporalTriggerEvent.Delete, builder);
    }

    private void AppendTemporalTrigger(
        string tableName,
        string? schema,
        IReadOnlyList<string> columns,
        TemporalMigrationContract contract,
        TemporalTriggerEvent triggerEvent,
        MigrationCommandListBuilder builder
    )
    {
        var eventName = triggerEvent
            .ToString()
            .ToLowerInvariant();

        var triggerName = MySqlTemporalMetadata.CreateTriggerName(schema, tableName, eventName);

        builder
            .Append("CREATE TRIGGER ")
            .Append(DelimitMigrationIdentifier(triggerName, schema))
            .Append(" BEFORE ")
            .Append(
                triggerEvent
                    .ToString()
                    .ToUpperInvariant())
            .Append(" ON ")
            .Append(DelimitMigrationIdentifier(tableName, schema))
            .AppendLine(" FOR EACH ROW")
            .AppendLine("BEGIN");

        using (builder.Indent())
        {
            builder

                // Reverse engineering recognizes only this provider-owned marker;
                // user triggers with similar SQL remain ordinary database objects.
                .Append("/* ")
                .Append(
                    MySqlTemporalMetadata.CreateEmulationMarker(
                        contract.HistorySchema,
                        contract.HistoryTable!,
                        contract.PeriodStartColumn,
                        contract.PeriodEndColumn))
                .AppendLine(" */");

            if (triggerEvent == TemporalTriggerEvent.Insert)
            {
                AppendSetNewPeriod(contract, "UTC_TIMESTAMP(6)", builder);
            }
            else
            {
                builder
                    .AppendLine("DECLARE __doka_temporal_timestamp datetime(6);")
                    .AppendLine("SET __doka_temporal_timestamp = UTC_TIMESTAMP(6);");

                AppendTemporalHistoryInsert(columns, contract, builder);

                if (triggerEvent == TemporalTriggerEvent.Update)
                {
                    AppendSetNewPeriod(contract, "__doka_temporal_timestamp", builder);
                }
            }
        }

        builder
            .Append("END")
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    private void AppendTemporalHistoryInsert(
        IReadOnlyList<string> columns,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("INSERT INTO ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .Append(" (");

        for (var index = 0; index < columns.Count; index++)
        {
            if (index > 0)
            {
                builder.Append(", ");
            }

            builder.Append(DelimitMigrationIdentifier(columns[index]));
        }

        builder.Append(") VALUES (");

        for (var index = 0; index < columns.Count; index++)
        {
            if (index > 0)
            {
                builder.Append(", ");
            }

            var column = columns[index];

            if (string.Equals(column, contract.PeriodEndColumn, StringComparison.Ordinal))
            {
                builder.Append("__doka_temporal_timestamp");
            }
            else
            {
                builder
                    .Append("OLD.")
                    .Append(DelimitMigrationIdentifier(column));
            }
        }

        builder.AppendLine(");");
    }

    private void AppendSetNewPeriod(
        TemporalMigrationContract contract,
        string timestampExpression,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("SET NEW.")
            .Append(DelimitMigrationIdentifier(contract.PeriodStartColumn))
            .Append(" = ")
            .Append(timestampExpression)
            .AppendLine(";")
            .Append("SET NEW.")
            .Append(DelimitMigrationIdentifier(contract.PeriodEndColumn))
            .Append(" = '")
            .Append(TemporalInfinity)
            .AppendLine("';");
    }

    private enum TemporalTriggerEvent
    {
        Insert,
        Update,
        Delete,
    }
}
