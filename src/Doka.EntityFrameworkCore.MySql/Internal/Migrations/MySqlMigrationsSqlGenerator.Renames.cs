namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMigrationsSqlGenerator
{
    /// <summary>
    /// Generates MySQL-specific RENAME TABLE syntax.
    /// MySQL uses <c>RENAME TABLE old TO new</c> instead of <c>ALTER TABLE ... RENAME TO</c>.
    /// </summary>
    protected override void Generate(
        RenameTableOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(builder);

        var newName = operation.NewName ?? operation.Name;

        var newSchema = operation.NewSchema ?? operation.Schema;

        if (string.Equals(operation.Name, newName, StringComparison.Ordinal)
            && string.Equals(operation.Schema, newSchema, StringComparison.Ordinal))
        {
            return;
        }

        var (sourceTemporalContract, targetTemporalContract) = GetTableRenameContracts(operation);

        if (sourceTemporalContract is not null
            && targetTemporalContract?.Support == ProviderSupportStatus.Native)
        {
            ThrowNativeTemporalSchemaChangeNotSupported(
                operation.Name,
                $"rename the table to '{newName}'");
        }

        if (sourceTemporalContract?.Support == ProviderSupportStatus.Emulated)
        {
            // WHY: The trigger names contain the table name. Triggers that outlive the rename could
            // no longer be found, not even when the table stops being temporal.
            AppendDropTemporalTriggers(operation.Name, operation.Schema, builder);
        }

        if (sourceTemporalContract?.Support == ProviderSupportStatus.Emulated
            && targetTemporalContract?.Support == ProviderSupportStatus.Emulated)
        {
            AppendRenameTable(
                operation.Name,
                operation.Schema,
                newName,
                newSchema,
                builder);

            AppendTemporalHistoryTableRename(sourceTemporalContract, targetTemporalContract, builder);
            AppendTemporalTriggersFromModel(
                newName,
                newSchema,
                model,
                FindCurrentTemporalContract(newName, newSchema, sourceTemporalContract, targetTemporalContract)
                ?? targetTemporalContract,
                builder);

            return;
        }

        AppendRenameTable(
            operation.Name,
            operation.Schema,
            newName,
            newSchema,
            builder);
    }

    private void AppendTemporalHistoryTableRename(
        TemporalMigrationContract source,
        TemporalMigrationContract target,
        MigrationCommandListBuilder builder
    )
    {
        if (HasSameHistoryTable(source, target))
        {
            return;
        }

        AppendRenameTable(
            source.HistoryTable!,
            source.HistorySchema,
            target.HistoryTable!,
            target.HistorySchema,
            builder);
    }

    private static bool HasSameHistoryTable(
        TemporalMigrationContract source,
        TemporalMigrationContract target
    ) => string.Equals(source.HistoryTable, target.HistoryTable, StringComparison.Ordinal)
        && string.Equals(source.HistorySchema, target.HistorySchema, StringComparison.Ordinal);

    private void AppendRenameTable(
        string name,
        string? schema,
        string newName,
        string? newSchema,
        MigrationCommandListBuilder builder
    )
    {
        builder
            .Append("RENAME TABLE ")
            .Append(DelimitMigrationIdentifier(name, schema))
            .Append(" TO ")
            .Append(DelimitMigrationIdentifier(newName, newSchema))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        builder.EndCommand();
    }

    /// <summary>
    /// Generates MySQL-specific column rename syntax. The two engines diverge here:
    /// MySQL 8.0+ and MariaDB 10.5.2+ accept the modern
    /// <c>ALTER TABLE ... RENAME COLUMN old TO new</c> form; older MariaDB versions
    /// require <c>ALTER TABLE ... CHANGE COLUMN old new &lt;full column definition&gt;</c>.
    /// The engine choice is read from the active <see cref="ProviderProfile" /> via
    /// <see cref="ProviderCapability.RenameColumn" />; the fallback path resolves
    /// the column definition from the post-rename <see cref="IModel" /> (post-rename
    /// because EF Core applies the operation to the model before invoking the
    /// generator, so the column entry already carries the new name). MySQL rejects a
    /// rename while another column expression reads the old name; such a rename is
    /// one statement with the definitions of the dependent columns.
    /// </summary>
    protected override void Generate(
        RenameColumnOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(builder);

        if (_combinedRenames.Contains(operation))
        {
            return;
        }

        var plan = CreateColumnRenamePlan(operation, model);

        TryGetTemporalMigrationContract(
            operation,
            operation.Table,
            sourceContract: true,
            out var sourceTemporalContract);

        TryGetTemporalMigrationContract(
            operation,
            operation.Table,
            sourceContract: false,
            out var targetTemporalContract);

        if (FindCurrentTemporalContract(
                operation.Table,
                operation.Schema,
                sourceTemporalContract,
                targetTemporalContract) is { } temporalContract)
        {
            if (temporalContract.Support == ProviderSupportStatus.Native)
            {
                ThrowNativeTemporalSchemaChangeNotSupported(
                    operation.Table,
                    $"rename column '{operation.Name}' to '{operation.NewName}'");
            }

            AppendDropTemporalTriggers(operation.Table, operation.Schema, builder);
            GenerateRenameColumn(operation, plan, model, builder);
            GenerateTemporalHistoryRename(operation, plan, temporalContract, builder);
            AppendTemporalTriggersFromModel(
                operation.Table,
                operation.Schema,
                model,
                temporalContract,
                builder);

            return;
        }

        GenerateRenameColumn(operation, plan, model, builder);
    }

    private void GenerateTemporalHistoryRename(
        RenameColumnOperation operation,
        MySqlColumnRenamePlan? plan,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        if (plan is not null)
        {
            GenerateTemporalHistoryDependentRename(plan, contract, builder);
            return;
        }

        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema))
            .Append(" RENAME COLUMN ")
            .Append(DelimitMigrationIdentifier(operation.Name))
            .Append(" TO ")
            .Append(DelimitMigrationIdentifier(operation.NewName))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    private void GenerateRenameColumn(
        RenameColumnOperation operation,
        MySqlColumnRenamePlan? plan,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        if (plan is not null)
        {
            GenerateDependentRename(operation, plan, model, builder);
            return;
        }

        if (_mySqlSingletonOptions.Profile?.GetSupport(ProviderCapability.RenameColumn) == ProviderSupportStatus.Native)
        {
            builder
                .Append("ALTER TABLE ")
                .Append(DelimitMigrationIdentifier(operation.Table, operation.Schema))
                .Append(" RENAME COLUMN ")
                .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name))
                .Append(" TO ")
                .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.NewName))
                .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

            builder.EndCommand();
            return;
        }

        AppendChangeColumnRename(operation, model, builder);
    }

    /// <summary>
    /// Engine fallback for MariaDB &lt; 10.5.2: emit
    /// <c>ALTER TABLE t CHANGE COLUMN old new &lt;column definition&gt;</c>. The full
    /// column definition is required by the older syntax; we recover it from the
    /// post-rename <see cref="IModel" /> entry.
    /// </summary>
    private void AppendChangeColumnRename(
        RenameColumnOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        var column = model
                ?.GetRelationalModel()
                .FindTable(operation.Table, operation.Schema)
                ?.Columns
                .FirstOrDefault(c => string.Equals(c.Name, operation.NewName, StringComparison.Ordinal))
            ?? throw new InvalidOperationException(
                $"Could not resolve the column definition for '{operation.Table}.{operation.NewName}' from the model. "
                + "The active engine version requires the MariaDB CHANGE COLUMN form for column rename, "
                + "which needs the post-rename column definition. Ensure the model contains the renamed column or "
                + "upgrade to MariaDB 10.5.2 or later (where RENAME COLUMN works without the column definition).");

        var columnOperation = MySqlColumnDefinitionOperations.Create(column);
        var requiresCommentSqlModeScope = RequiresDdlCommentSqlModeScope(columnOperation.Comment);
        ValidateDdlCommentSqlModeScope(columnOperation);
        if (requiresCommentSqlModeScope)
        {
            AppendDdlCommentSqlModeScopeStart(builder);
        }

        builder
            .Append("ALTER TABLE ")
            .Append(DelimitMigrationIdentifier(operation.Table, operation.Schema))
            .Append(" CHANGE COLUMN ")
            .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name))
            .Append(" ");

        ColumnDefinition(
            operation.Schema,
            operation.Table,
            operation.NewName,
            columnOperation,
            model,
            builder);

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        if (requiresCommentSqlModeScope)
        {
            AppendDdlCommentSqlModeScopeEnd(builder);
        }

        builder.EndCommand();
    }
}
