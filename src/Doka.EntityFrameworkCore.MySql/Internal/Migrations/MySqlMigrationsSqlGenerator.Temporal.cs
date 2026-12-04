namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMigrationsSqlGenerator
{
    private const string TemporalInfinity = "9999-12-31 23:59:59.999999";

    private TemporalMigrationContract? FindTemporalMigrationContract(
        CreateTableOperation operation
    ) => TryGetTemporalMigrationContract(operation, operation.Name, sourceContract: false, out var contract)
        ? contract
        : null;

    private bool TryGetTemporalMigrationContract(
        MigrationOperation operation,
        string tableName,
        bool sourceContract,
        out TemporalMigrationContract? contract
    )
    {
        var isTemporalAnnotation = sourceContract
            ? MySqlAnnotationNames.TemporalSourceIsTemporal
            : MySqlAnnotationNames.IsTemporal;

        if (operation.FindAnnotation(isTemporalAnnotation)
            ?.Value is not true)
        {
            contract = null;
            return false;
        }

        var historyTableAnnotation = sourceContract
            ? MySqlAnnotationNames.TemporalSourceHistoryTable
            : MySqlAnnotationNames.TemporalHistoryTable;

        var historySchemaAnnotation = sourceContract
            ? MySqlAnnotationNames.TemporalSourceHistorySchema
            : MySqlAnnotationNames.TemporalHistorySchema;

        var periodStartAnnotation = sourceContract
            ? MySqlAnnotationNames.TemporalSourcePeriodStartColumn
            : MySqlAnnotationNames.TemporalPeriodStartColumn;

        var periodEndAnnotation = sourceContract
            ? MySqlAnnotationNames.TemporalSourcePeriodEndColumn
            : MySqlAnnotationNames.TemporalPeriodEndColumn;

        var support = Profile.GetSupport(ProviderCapability.TemporalTables);
        var periodStartColumn = GetRequiredTemporalAnnotation(operation, tableName, periodStartAnnotation);
        var periodEndColumn = GetRequiredTemporalAnnotation(operation, tableName, periodEndAnnotation);

        var historyTable = operation.FindAnnotation(historyTableAnnotation)
            ?.Value as string;

        var historySchema = operation.FindAnnotation(historySchemaAnnotation)
            ?.Value as string;

        if (support == ProviderSupportStatus.Emulated
            && string.IsNullOrWhiteSpace(historyTable))
        {
            throw new InvalidOperationException(
                $"Temporal table '{tableName}' requires an external history table on MySQL.");
        }

        contract = new TemporalMigrationContract(
            support,
            historyTable,
            historySchema,
            periodStartColumn,
            periodEndColumn);

        return true;
    }

    private bool TryAppendTemporalPeriodColumnDefinition(
        string name,
        ColumnOperation operation,
        MigrationCommandListBuilder builder
    )
    {
        var isPeriodStart = IsTemporalPeriodColumn(name, operation, MySqlAnnotationNames.TemporalPeriodStartColumn);
        var isPeriodEnd = IsTemporalPeriodColumn(name, operation, MySqlAnnotationNames.TemporalPeriodEndColumn);

        if (!isPeriodStart
            && !isPeriodEnd)
        {
            return false;
        }

        var support = Profile.GetSupport(ProviderCapability.TemporalTables);

        AppendTemporalPeriodColumnDefinition(name, isPeriodStart, support, builder);

        return true;
    }

    private void AppendTemporalPeriodColumnDefinition(
        string name,
        bool isPeriodStart,
        ProviderSupportStatus support,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append(DelimitMigrationIdentifier(name))
            .Append(
                support == ProviderSupportStatus.Native
                    ? " timestamp(6)"
                    : " datetime(6)");

        if (support == ProviderSupportStatus.Native)
        {
            builder.Append(
                isPeriodStart
                    ? " GENERATED ALWAYS AS ROW START"
                    : " GENERATED ALWAYS AS ROW END");
        }
        else
        {
            builder
                .Append(" NOT NULL DEFAULT ")
                .Append(
                    isPeriodStart
                        ? "CURRENT_TIMESTAMP(6)"
                        : $"'{TemporalInfinity}'");
        }
    }

    private static bool IsTemporalPeriodColumn(
        string columnName,
        MigrationOperation operation,
        string annotationName
    )
    {
        var annotationValue = operation.FindAnnotation(annotationName)
            ?.Value;

        // Initial CREATE TABLE operations retain the boolean column marker,
        // whereas model transitions project the table contract as the period
        // column name. Both shapes identify the same physical column contract.
        return annotationValue is true
            || (annotationValue is string annotatedColumnName
                && string.Equals(columnName, annotatedColumnName, StringComparison.Ordinal));
    }

    private void AppendNativeTemporalPeriod(
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .AppendLine(",")
            .Append("PERIOD FOR SYSTEM_TIME (")
            .Append(DelimitMigrationIdentifier(contract.PeriodStartColumn))
            .Append(", ")
            .Append(DelimitMigrationIdentifier(contract.PeriodEndColumn))
            .AppendLine(")");
    }

    private static void AppendTemporalTableOptions(
        CreateTableOperation operation,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        if (contract.Support == ProviderSupportStatus.Native)
        {
            builder.Append(" WITH SYSTEM VERSIONING");
            return;
        }

        if (operation.FindAnnotation(MySqlAnnotationNames.StorageEngine)
            ?.Value is null)
        {
            // Trigger side effects roll back with the source statement only when
            // both the current and history tables use a transactional engine.
            builder.Append(" ENGINE = InnoDB");
        }
    }

    private void AppendNativeTemporalActivation(
        string tableName,
        string? schema,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(tableName, schema))
            .Append(" ADD ");

        AppendTemporalPeriodColumnDefinition(
            contract.PeriodStartColumn,
            isPeriodStart: true,
            ProviderSupportStatus.Native,
            builder);

        builder.Append(", ADD ");
        AppendTemporalPeriodColumnDefinition(
            contract.PeriodEndColumn,
            isPeriodStart: false,
            ProviderSupportStatus.Native,
            builder);

        builder
            .Append(", ADD PERIOD FOR SYSTEM_TIME (")
            .Append(DelimitMigrationIdentifier(contract.PeriodStartColumn))
            .Append(", ")
            .Append(DelimitMigrationIdentifier(contract.PeriodEndColumn))
            .Append("), ADD SYSTEM VERSIONING")
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    private void AppendNativeTemporalDeactivation(
        string tableName,
        string? schema,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder

            // MariaDB rejects structural changes to a system-versioned table in
            // its safe default mode. SET STATEMENT confines KEEP to this one
            // destructive deactivation statement and restores the session value
            // even when execution fails.
            .Append("SET STATEMENT system_versioning_alter_history=KEEP FOR ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(tableName, schema))
            .Append(" DROP SYSTEM VERSIONING, DROP PERIOD FOR SYSTEM_TIME, DROP COLUMN ")
            .Append(DelimitMigrationIdentifier(contract.PeriodStartColumn))
            .Append(", DROP COLUMN ")
            .Append(DelimitMigrationIdentifier(contract.PeriodEndColumn))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    private static void ThrowNativeTemporalSchemaChangeNotSupported(
        string tableName,
        string operationDescription
    ) => throw new InvalidOperationException(
        $"Cannot {operationDescription} on native MariaDB temporal table '{tableName}'. "
        + "MariaDB's safe system-versioning alteration mode rejects structural changes, while its permissive "
        + "mode can make retained history inaccurate. Migrate the data through an explicitly reviewed "
        + "replacement-table operation instead of weakening history correctness.");

    private void AppendCharacterSetAndCollation(
        CreateTableOperation operation,
        MigrationCommandListBuilder builder
    )
    {
        var charSet = GetValidatedOptionalIdentifierAnnotation(operation, MySqlAnnotationNames.CharSet);
        var collation = GetValidatedTableCollation(operation);

        ValidateCharacterSetAndCollation(charSet, collation);

        if (charSet is not null)
        {
            builder
                .Append(" CHARACTER SET ")
                .Append(charSet);
        }

        if (collation is not null)
        {
            builder
                .Append(" COLLATE ")
                .Append(collation);
        }
    }

    private static string GetRequiredTemporalAnnotation(
        MigrationOperation operation,
        string tableName,
        string annotationName
    ) => operation.FindAnnotation(annotationName)
            ?.Value as string
        ?? throw new InvalidOperationException(
            $"Temporal table '{tableName}' is missing required annotation '{annotationName}'.");

    private sealed class TemporalMigrationContract
    {
        public TemporalMigrationContract(
            ProviderSupportStatus support,
            string? historyTable,
            string? historySchema,
            string periodStartColumn,
            string periodEndColumn
        )
        {
            Support = support;
            HistoryTable = historyTable;
            HistorySchema = historySchema;
            PeriodStartColumn = periodStartColumn;
            PeriodEndColumn = periodEndColumn;
        }

        public ProviderSupportStatus Support { get; }

        public string? HistoryTable { get; }

        public string? HistorySchema { get; }

        public string PeriodStartColumn { get; }

        public string PeriodEndColumn { get; }
    }
}
