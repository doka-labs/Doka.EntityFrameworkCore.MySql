namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMigrationsSqlGenerator
{
    private void AppendTemporalEmulation(
        CreateTableOperation operation,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        AppendTemporalHistoryTable(operation, contract, builder);
        AppendTemporalTriggers(
            operation.Name,
            operation.Schema,
            GetTemporalTriggerColumns(operation.Columns),
            contract,
            builder);
    }

    private void AppendTemporalHistoryTable(
        CreateTableOperation operation,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("CREATE TABLE ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .AppendLine(" (");

        using (builder.Indent())
        {
            for (var index = 0; index < operation.Columns.Count; index++)
            {
                var column = operation.Columns[index];
                AppendTemporalHistoryColumn(column, contract, builder);

                if (index < operation.Columns.Count - 1)
                {
                    builder.AppendLine(",");
                }
                else
                {
                    builder.AppendLine();
                }
            }
        }

        builder.Append(") ENGINE = InnoDB");

        AppendCharacterSetAndCollation(operation, builder);

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        EndStatement(builder);
    }

    private void AppendTemporalHistoryColumn(
        ColumnOperation column,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder.Append(DelimitMigrationIdentifier(column.Name));

        if (string.Equals(column.Name, contract.PeriodStartColumn, StringComparison.Ordinal)
            || string.Equals(column.Name, contract.PeriodEndColumn, StringComparison.Ordinal))
        {
            builder.Append(" datetime(6) NOT NULL");
            return;
        }

        var storeType = column.ColumnType
            ?? Dependencies.TypeMappingSource.FindMapping(column.ClrType)
                ?.StoreType
            ?? throw new InvalidOperationException(
                $"Could not resolve the store type for temporal history column '{column.Name}'.");

        builder
            .Append(" ")
            .Append(storeType);

        var collation = ValidateOptionalIdentifier(
            column.Collation,
            RelationalAnnotationNames.Collation);

        if (collation is not null)
        {
            builder
                .Append(" COLLATE ")
                .Append(collation);
        }

        if (!string.IsNullOrWhiteSpace(column.ComputedColumnSql))
        {
            AppendTemporalGeneratedColumnExpression(
                column.ComputedColumnSql,
                column.IsStored,
                column.IsNullable,
                builder);

            return;
        }

        builder.Append(
            column.IsNullable
                ? " NULL"
                : " NOT NULL");
    }

    private void AppendTemporalEmulation(
        string tableName,
        string? schema,
        IModel? model,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        var table = GetRequiredTemporalTable(model, tableName, schema);
        AppendTemporalHistoryTable(table, contract, builder);
        AppendTemporalTriggers(tableName, schema, GetTemporalTriggerColumns(table.Columns), contract, builder);
    }

    private void AppendTemporalHistoryTable(
        ITable table,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        var columns = table.Columns.ToArray();

        builder
            .Append("CREATE TABLE ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .AppendLine(" (");

        using (builder.Indent())
        {
            for (var index = 0; index < columns.Length; index++)
            {
                AppendTemporalHistoryColumn(columns[index], contract, builder);

                if (index < columns.Length - 1)
                {
                    builder.AppendLine(",");
                }
                else
                {
                    builder.AppendLine();
                }
            }
        }

        builder.Append(") ENGINE = InnoDB");

        var charSet = GetValidatedOptionalIdentifierAnnotation(table, MySqlAnnotationNames.CharSet);
        var collation = GetValidatedTableCollation(table);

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

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        EndStatement(builder);
    }

    private void AppendTemporalHistoryColumn(
        IColumn column,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append(DelimitMigrationIdentifier(column.Name))
            .Append(" ");

        if (string.Equals(column.Name, contract.PeriodStartColumn, StringComparison.Ordinal)
            || string.Equals(column.Name, contract.PeriodEndColumn, StringComparison.Ordinal))
        {
            builder.Append("datetime(6) NOT NULL");
            return;
        }

        builder.Append(column.StoreType);

        var collation = GetValidatedOptionalIdentifierAnnotation(
            column,
            RelationalAnnotationNames.Collation);

        if (collation is not null)
        {
            builder
                .Append(" COLLATE ")
                .Append(collation);
        }

        if (!string.IsNullOrWhiteSpace(column.ComputedColumnSql))
        {
            AppendTemporalGeneratedColumnExpression(
                column.ComputedColumnSql,
                column.IsStored,
                column.IsNullable,
                builder);

            return;
        }

        builder.Append(
            column.IsNullable
                ? " NULL"
                : " NOT NULL");
    }

    private void AppendTemporalGeneratedColumnExpression(
        string computedColumnSql,
        bool? isStored,
        bool isNullable,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append(" GENERATED ALWAYS AS (")
            .Append(computedColumnSql)
            .Append(") ")
            .Append(
                isStored == true
                    ? GetStoredGeneratedColumnKeyword()
                    : "VIRTUAL");

        if (!isNullable
            && Profile.GetSupport(ProviderCapability.GeneratedColumnNullabilityClause) == ProviderSupportStatus.Native)
        {
            builder.Append(" NOT NULL");
        }
    }

    private void AppendTemporalHistoryColumnAddition(
        AddColumnOperation operation,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .Append(" ADD ");

        AppendTemporalHistoryColumn(operation, contract, builder);

        var hasTemporaryDefault = string.IsNullOrWhiteSpace(operation.ComputedColumnSql)
            && (operation.DefaultValue is not null || !string.IsNullOrWhiteSpace(operation.DefaultValueSql));

        if (hasTemporaryDefault)
        {
            var storeType = operation.ColumnType
                ?? Dependencies.TypeMappingSource.FindMapping(operation.ClrType)
                    ?.StoreType
                ?? throw new InvalidOperationException(
                    $"Could not resolve the store type for temporal history column '{operation.Name}'.");

            DefaultValue(operation.DefaultValue, operation.DefaultValueSql, storeType, builder);
        }

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        EndStatement(builder);

        if (hasTemporaryDefault)
        {
            builder
                .Append("ALTER TABLE ")
                .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
                .Append(" ALTER COLUMN ")
                .Append(DelimitMigrationIdentifier(operation.Name))
                .Append(" DROP DEFAULT")
                .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

            EndStatement(builder);
        }
    }

    private void AppendTemporalHistoryColumnAlteration(
        AlterColumnOperation operation,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        if (RequiresGeneratedColumnRecreation(operation))
        {
            builder
                .Append("ALTER TABLE ")
                .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
                .Append(" DROP COLUMN ")
                .Append(DelimitMigrationIdentifier(operation.Name))
                .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

            EndStatement(builder);

            builder
                .Append("ALTER TABLE ")
                .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
                .Append(" ADD ");

            AppendTemporalHistoryColumn(operation, contract, builder);

            builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
            EndStatement(builder);
            return;
        }

        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .Append(" MODIFY COLUMN ");

        AppendTemporalHistoryColumn(operation, contract, builder);

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
        EndStatement(builder);
    }

    private void AppendTemporalHistoryColumnDrop(
        DropColumnOperation operation,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .Append(" DROP COLUMN ")
            .Append(DelimitMigrationIdentifier(operation.Name))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    private void AppendDropTemporalHistoryTable(
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("DROP TABLE ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }
}
