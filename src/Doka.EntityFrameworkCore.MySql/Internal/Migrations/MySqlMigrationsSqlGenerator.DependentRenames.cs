namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Renames columns together with the columns whose expressions read them.</summary>
internal sealed partial class MySqlMigrationsSqlGenerator
{
    private readonly HashSet<RenameColumnOperation> _combinedRenames = [];
    private IReadOnlyList<MigrationOperation> _operations = [];

    /// <summary>
    /// Plans the combined statement for a rename, or returns <see langword="null" />
    /// when the plain rename is sufficient.
    /// </summary>
    private MySqlColumnRenamePlan? CreateColumnRenamePlan(
        RenameColumnOperation operation,
        IModel? model
    )
    {
        if (!Profile.Engine.Has(EngineCapability.RenameColumnRequiresDependentDefinitions))
        {
            return null;
        }

        // WHY: A custom handler can render a rename that is not part of the migration's own operation
        // list. The target model alone does not tell an existing column from one that a later operation
        // adds, and a statement that restates a missing column fails.
        if (_operationOrdinal < 0
            || _operationOrdinal >= _operations.Count
            || !ReferenceEquals(_operations[_operationOrdinal], operation))
        {
            return null;
        }

        var plan = MySqlColumnRenamePlan.Create(
            operation,
            _operations
                .Skip(_operationOrdinal + 1)
                .ToArray(),
            model
                ?.GetRelationalModel()
                .FindTable(operation.Table, operation.Schema));

        if (plan is not null)
        {
            _combinedRenames.UnionWith(plan.CombinedOperations);
        }

        return plan;
    }

    private void GenerateDependentRename(
        RenameColumnOperation operation,
        MySqlColumnRenamePlan plan,
        IModel? model,
        MigrationCommandListBuilder builder
    )
    {
        var requiresCommentSqlModeScope =
            plan.Dependents.Any(static dependent => RequiresDdlCommentSqlModeScope(dependent.Comment));

        foreach (var dependent in plan.Dependents)
        {
            ValidateDdlCommentSqlModeScope(dependent, requiresCommentSqlModeScope);
        }

        if (requiresCommentSqlModeScope)
        {
            AppendDdlCommentSqlModeScopeStart(builder);
        }

        AppendDependentRename(
            DelimitMigrationIdentifier(operation.Table, operation.Schema),
            plan.Renames,
            plan.Dependents,
            dependent => ColumnDefinition(
                operation.Schema,
                operation.Table,
                dependent.Name,
                dependent,
                model,
                builder),
            builder);

        if (requiresCommentSqlModeScope)
        {
            AppendDdlCommentSqlModeScopeEnd(builder);
        }

        EndStatement(builder);
    }

    private void GenerateTemporalHistoryDependentRename(
        MySqlColumnRenamePlan plan,
        TemporalMigrationContract contract,
        MigrationCommandListBuilder builder
    )
    {
        // WHY: The history table recomputes generated columns but stores no defaults.
        var dependents = plan
            .Dependents
            .Where(static dependent => !string.IsNullOrWhiteSpace(dependent.ComputedColumnSql))
            .ToArray();

        AppendDependentRename(
            DelimitMigrationIdentifier(contract.HistoryTable!, contract.HistorySchema),
            plan.Renames,
            dependents,
            dependent => AppendTemporalHistoryColumn(dependent, contract, builder),
            builder);

        EndStatement(builder);
    }

    /// <summary>
    /// Appends the renames and the restated definitions as one statement.
    /// </summary>
    private void AppendDependentRename(
        string delimitedTable,
        MySqlColumnRenamePlan.ColumnRename[] renames,
        ColumnOperation[] dependents,
        Action<ColumnOperation> appendDefinition,
        MigrationCommandListBuilder builder
    )
    {
        // WHY: MySQL checks the expressions against the columns the whole statement produces. It rejects
        // the rename if an expression still reads the old name, so a second statement comes too late.
        // Source: https://dev.mysql.com/doc/refman/8.4/en/alter-table.html
        builder
            .Append("ALTER TABLE ")
            .Append(delimitedTable);

        var separator = " ";

        foreach (var rename in renames)
        {
            if (dependents.Any(dependent => string.Equals(dependent.Name, rename.NewName, StringComparison.Ordinal)))
            {
                continue;
            }

            builder
                .Append(separator)
                .Append("RENAME COLUMN ")
                .Append(DelimitMigrationIdentifier(rename.Name))
                .Append(" TO ")
                .Append(DelimitMigrationIdentifier(rename.NewName));

            separator = ", ";
        }

        foreach (var dependent in dependents)
        {
            var rename = renames.FirstOrDefault(candidate => string.Equals(
                candidate.NewName,
                dependent.Name,
                StringComparison.Ordinal));

            builder
                .Append(separator)
                .Append(
                    rename is null
                        ? "MODIFY COLUMN "
                        : $"CHANGE COLUMN {DelimitMigrationIdentifier(rename.Name)} ");

            appendDefinition(dependent);
            separator = ", ";
        }

        builder.AppendLine(Dependencies.SqlGenerationHelper.StatementTerminator);
    }
}
