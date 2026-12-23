namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMigrationsSqlGenerator
{
    protected override void Generate(
        AlterDatabaseOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(builder);

        var charSet = GetValidatedOptionalIdentifierAnnotation(operation, MySqlAnnotationNames.CharSet);
        var collation = GetValidatedDatabaseCollation(operation);
        var sourceCharSet = GetValidatedOptionalIdentifierAnnotation(
            operation.OldDatabase,
            MySqlAnnotationNames.CharSet);

        var sourceCollation = ValidateOptionalIdentifier(
            operation.OldDatabase.Collation,
            RelationalAnnotationNames.Collation);

        ValidateCharacterSetAndCollation(charSet, collation);
        ValidateCharacterSetAndCollation(sourceCharSet, sourceCollation);

        if (charSet is null
            && collation is null)
        {
            if (sourceCharSet is not null
                || sourceCollation is not null)
            {
                throw new InvalidOperationException(
                    "Removing explicit database character-set or collation metadata requires an explicit target value.");
            }

            return;
        }

        builder.Append("ALTER DATABASE");

        if (charSet is not null)
        {
            builder
                .Append(" CHARACTER SET = ")
                .Append(charSet);
        }

        if (collation is not null)
        {
            builder
                .Append(" COLLATE = ")
                .Append(collation);
        }

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    protected override void Generate(
        CreateTableOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(builder);

        var temporalContract = FindTemporalMigrationContract(operation);
        TryGetApplicationTimeMigrationContract(
            operation,
            operation.Name,
            sourceContract: false,
            out var applicationTimeContract);

        if (temporalContract?.Support == ProviderSupportStatus.Emulated
            && !terminate)
        {
            throw new InvalidOperationException(
                "A temporal CREATE TABLE operation using MySQL emulation must terminate its commands.");
        }

        ValidateDdlCommentSqlModeScope(operation);
        var requiresCommentSqlModeScope = RequiresDdlCommentSqlModeScope(operation);
        if (requiresCommentSqlModeScope)
        {
            if (!terminate)
            {
                throw new InvalidOperationException(
                    "A CREATE TABLE operation with backslashes in DDL comments must terminate its command.");
            }

            AppendDdlCommentSqlModeScopeStart(builder);
        }

        builder
            .Append("CREATE TABLE ")
            .Append(DelimitMigrationIdentifier(operation.Name, operation.Schema))
            .AppendLine(" (");

        using (builder.Indent())
        {
            CreateTableColumns(operation, model, builder);
            CreateTableConstraints(operation, model, builder);
            AppendAutoIncrementSupportingIndex(operation, builder);

            if (applicationTimeContract is not null)
            {
                AppendApplicationTimePeriod(applicationTimeContract, builder);
            }

            if (temporalContract?.Support == ProviderSupportStatus.Native)
            {
                AppendNativeTemporalPeriod(temporalContract, builder);
            }
        }

        builder.Append(")");

        AppendTableOptions(operation, builder);

        if (temporalContract is not null)
        {
            AppendTemporalTableOptions(operation, temporalContract, builder);
        }

        if (terminate)
        {
            builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

            if (requiresCommentSqlModeScope)
            {
                AppendDdlCommentSqlModeScopeEnd(builder);
            }

            EndStatement(builder);

            if (temporalContract?.Support == ProviderSupportStatus.Emulated)
            {
                AppendTemporalEmulation(operation, temporalContract, builder);
            }
        }
    }

    protected override void Generate(
        AlterTableOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(builder);

        TryGetTemporalMigrationContract(
            operation,
            operation.Name,
            sourceContract: true,
            out var sourceTemporalContract);

        TryGetTemporalMigrationContract(
            operation,
            operation.Name,
            sourceContract: false,
            out var targetTemporalContract);

        var generatedTemporalTransition = AppendTemporalTransition(
            operation,
            model,
            sourceTemporalContract,
            targetTemporalContract,
            builder);

        var generatedApplicationTimeTransition = AppendApplicationTimeTransition(operation, builder);
        AppendTableOptionTransition(operation, builder);

        if (generatedTemporalTransition || generatedApplicationTimeTransition)
        {
            return;
        }

        if (sourceTemporalContract?.Support == ProviderSupportStatus.Native
            && targetTemporalContract?.Support == ProviderSupportStatus.Native
            && !string.Equals(operation.Comment, operation.OldTable.Comment, StringComparison.Ordinal))
        {
            ThrowNativeTemporalSchemaChangeNotSupported(
                operation.Name,
                "alter its table comment");
        }

        if (string.Equals(operation.Comment, operation.OldTable.Comment, StringComparison.Ordinal))
        {
            return;
        }

        AppendTableComment(operation, builder);
    }

    /// <summary>
    /// Applies the temporal part of a table change. Returns whether the change
    /// activated or removed system versioning.
    /// </summary>
    private bool AppendTemporalTransition(
        AlterTableOperation operation,
        IModel? model,
        TemporalMigrationContract? sourceTemporalContract,
        TemporalMigrationContract? targetTemporalContract,
        MigrationCommandListBuilder builder
    )
    {
        if (sourceTemporalContract is null
            && targetTemporalContract is not null)
        {
            if (targetTemporalContract.Support == ProviderSupportStatus.Native)
            {
                AppendNativeTemporalActivation(
                    operation.Name,
                    operation.Schema,
                    targetTemporalContract,
                    builder);
            }
            else
            {
                AppendTemporalEmulation(
                    operation.Name,
                    operation.Schema,
                    model,
                    targetTemporalContract,
                    builder);
            }

            return true;
        }

        if (sourceTemporalContract is not null
            && targetTemporalContract is null)
        {
            if (sourceTemporalContract.Support == ProviderSupportStatus.Native)
            {
                AppendNativeTemporalDeactivation(
                    operation.Name,
                    operation.Schema,
                    sourceTemporalContract,
                    builder);
            }
            else
            {
                AppendDropTemporalTriggers(operation.Name, operation.Schema, builder);
                AppendDropTemporalHistoryTable(sourceTemporalContract, builder);
            }

            return true;
        }

        if (sourceTemporalContract?.Support == ProviderSupportStatus.Emulated
            && targetTemporalContract?.Support == ProviderSupportStatus.Emulated)
        {
            AppendTemporalHistoryTableChange(
                operation,
                model,
                sourceTemporalContract,
                targetTemporalContract,
                builder);
        }

        return false;
    }

    /// <summary>Renames the history table when only its own name changes.</summary>
    private void AppendTemporalHistoryTableChange(
        AlterTableOperation operation,
        IModel? model,
        TemporalMigrationContract source,
        TemporalMigrationContract target,
        MigrationCommandListBuilder builder
    )
    {
        // WHY: A rename of the current table already gave the history table its final name.
        if (HasSameHistoryTable(source, target)
            || FindCompletedTableRename(operation.Name, operation.Schema) is not null)
        {
            return;
        }

        AppendDropTemporalTriggers(operation.Name, operation.Schema, builder);
        AppendTemporalHistoryTableRename(source, target, builder);
        AppendTemporalTriggersFromModel(
            operation.Name,
            operation.Schema,
            model,
            FindCurrentTemporalContract(operation.Name, operation.Schema, source, target) ?? target,
            builder);
    }

    protected override void Generate(
        EnsureSchemaOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(builder);

        builder
            .Append("CREATE DATABASE IF NOT EXISTS ")
            .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(operation.Name))
            .AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);

        EndStatement(builder);
    }

    protected override void Generate(
        DropTableOperation operation,
        IModel? model,
        MigrationCommandListBuilder builder,
        bool terminate = true
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(builder);

        TryGetTemporalMigrationContract(
            operation,
            operation.Name,
            sourceContract: true,
            out var sourceTemporalContract);

        if (sourceTemporalContract?.Support == ProviderSupportStatus.Emulated
            && !terminate)
        {
            throw new InvalidOperationException(
                "A temporal DROP TABLE operation using MySQL emulation must terminate its commands.");
        }

        base.Generate(operation, model, builder, terminate);

        if (terminate && sourceTemporalContract?.Support == ProviderSupportStatus.Emulated)
        {
            // MySQL drops the provider-owned triggers together with the current
            // table, but the external history table has its own lifecycle.
            AppendDropTemporalHistoryTable(sourceTemporalContract, builder);
        }
    }

    private static void ValidateDdlCommentSqlModeScope(
        CreateTableOperation operation
    )
    {
        if (!RequiresDdlCommentSqlModeScope(operation))
        {
            return;
        }

        foreach (var column in operation.Columns)
        {
            ValidateDdlCommentSqlModeScope(column, scopeRequired: true);
        }

        if (operation.CheckConstraints.Any(static constraint => constraint.Sql.Contains('\\')))
        {
            throw new InvalidOperationException(
                "DDL comments containing backslashes cannot be combined with a check constraint "
                + "whose caller-authored SQL also contains a backslash.");
        }
    }
}
