namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Resolves the state of an emulated temporal table between two operations of one migration.</summary>
internal sealed partial class MySqlMigrationsSqlGenerator
{
    /// <summary>
    /// Resolves the temporal contract that holds directly after the current
    /// operation, or <see langword="null" /> when the operation does not change a
    /// table that is temporal before and after the migration.
    /// </summary>
    private TemporalMigrationContract? FindCurrentTemporalContract(
        string tableName,
        string? schema,
        TemporalMigrationContract? source,
        TemporalMigrationContract? target
    )
    {
        var changes = GetPendingTableChanges(tableName, schema);
        var pendingRename = changes
            .OfType<RenameTableOperation>()
            .FirstOrDefault();

        var completedRename = FindCompletedTableRename(tableName, schema);

        // WHY: Each annotation comes from the model that knows the table under the operation's name.
        // Next to a table rename only one model does, whereas the rename itself carries both contracts.
        if ((pendingRename ?? completedRename) is { } tableRename)
        {
            (source, target) = GetTableRenameContracts(tableRename);
        }

        if (source is null
            || target is null)
        {
            return null;
        }

        if (target.Support != ProviderSupportStatus.Emulated)
        {
            return target;
        }

        var historyIsPending = pendingRename is not null
            || (completedRename is null && changes.Any(static change => change is AlterTableOperation));

        var history = historyIsPending
            ? source
            : target;

        var periodStart = target.PeriodStartColumn;
        var periodEnd = target.PeriodEndColumn;

        foreach (var rename in changes
            .OfType<RenameColumnOperation>()
            .Reverse())
        {
            periodStart = UndoRename(periodStart, rename);
            periodEnd = UndoRename(periodEnd, rename);
        }

        return new TemporalMigrationContract(
            target.Support,
            history.HistoryTable,
            history.HistorySchema,
            periodStart,
            periodEnd);
    }

    private (TemporalMigrationContract? Source, TemporalMigrationContract? Target) GetTableRenameContracts(
        RenameTableOperation operation
    )
    {
        var newName = operation.NewName ?? operation.Name;
        var newSchema = operation.NewSchema ?? operation.Schema;

        TryGetTemporalMigrationContract(operation, operation.Name, sourceContract: true, out var source);
        TryGetTemporalMigrationContract(operation, newName, sourceContract: false, out var target);

        // WHY: EF Core copies the annotations of the old table to the rename. They claim a temporal
        // target even when the table change of the same migration removes the history.
        var losesHistory = _operations
            .OfType<AlterTableOperation>()
            .Any(alter => IsSameTable((alter.Name, alter.Schema), newName, newSchema)
                && alter.FindAnnotation(MySqlAnnotationNames.TemporalSourceIsTemporal)
                    ?.Value is true
                && alter.FindAnnotation(MySqlAnnotationNames.IsTemporal)
                    ?.Value is not true);

        return (
            source,
            losesHistory
                ? null
                : target);
    }

    /// <summary>
    /// Lists the columns a trigger can read directly after the current operation.
    /// </summary>
    /// <remarks>
    /// The generator receives only the model after the migration. The columns in
    /// between are that model without the changes that are still to come.
    /// </remarks>
    private string[] GetCurrentTemporalTriggerColumns(
        string tableName,
        string? schema,
        IModel? model
    )
    {
        var changes = GetPendingTableChanges(tableName, schema);
        var pendingRename = changes
            .OfType<RenameTableOperation>()
            .LastOrDefault();

        var table = GetRequiredTemporalTable(
            model,
            pendingRename?.NewName ?? tableName,
            pendingRename is null
                ? schema
                : pendingRename.NewSchema ?? pendingRename.Schema);

        var columns = GetTemporalTriggerColumns(table.Columns)
            .ToList();

        foreach (var change in changes.Reverse())
        {
            UndoColumnChange(columns, change);
        }

        return columns.ToArray();
    }

    private static void UndoColumnChange(
        List<string> columns,
        MigrationOperation change
    )
    {
        switch (change)
        {
            case AddColumnOperation add:
                columns.Remove(add.Name);
                break;
            case DropColumnOperation drop when drop.FindAnnotation(MySqlAnnotationNames.TemporalSourceIsGenerated)
                ?.Value is not true:
                columns.Add(drop.Name);
                break;
            case RenameColumnOperation rename when columns.IndexOf(rename.NewName) is >= 0 and var index:
                columns[index] = rename.Name;
                break;
            case AlterColumnOperation alter:
                columns.Remove(alter.Name);

                if (string.IsNullOrWhiteSpace(alter.OldColumn.ComputedColumnSql))
                {
                    columns.Add(alter.Name);
                }

                break;
        }
    }

    private static string UndoRename(
        string columnName,
        RenameColumnOperation rename
    ) => string.Equals(columnName, rename.NewName, StringComparison.Ordinal)
        ? rename.Name
        : columnName;

    /// <summary>
    /// Lists the operations after the current one that change the table or its
    /// columns, and follows the table through a rename.
    /// </summary>
    private MigrationOperation[] GetPendingTableChanges(
        string tableName,
        string? schema
    )
    {
        List<MigrationOperation> changes = [];

        foreach (var operation in _operations.Skip(_operationOrdinal + 1))
        {
            // WHY: A combined rename already ran as part of an earlier statement.
            if (GetChangedTable(operation) is not { } changed
                || !IsSameTable(changed, tableName, schema)
                || (operation is RenameColumnOperation renameColumn && _combinedRenames.Contains(renameColumn)))
            {
                continue;
            }

            changes.Add(operation);

            if (operation is RenameTableOperation renameTable)
            {
                tableName = renameTable.NewName ?? renameTable.Name;
                schema = renameTable.NewSchema ?? renameTable.Schema;
            }
        }

        return changes.ToArray();
    }

    /// <summary>
    /// Finds the rename that gave the table its current name, including the
    /// current operation.
    /// </summary>
    private RenameTableOperation? FindCompletedTableRename(
        string tableName,
        string? schema
    ) => _operations
        .Take(_operationOrdinal + 1)
        .OfType<RenameTableOperation>()
        .LastOrDefault(rename => IsSameTable(
            (rename.NewName ?? rename.Name, rename.NewSchema ?? rename.Schema),
            tableName,
            schema));

    private static (string Name, string? Schema)? GetChangedTable(
        MigrationOperation operation
    ) => operation switch
    {
        RenameTableOperation rename => (rename.Name, rename.Schema),
        AlterTableOperation alter => (alter.Name, alter.Schema),
        DropColumnOperation drop => (drop.Table, drop.Schema),
        RenameColumnOperation rename => (rename.Table, rename.Schema),
        ColumnOperation column => (column.Table, column.Schema),
        _ => null,
    };

    private static bool IsSameTable(
        (string Name, string? Schema) table,
        string name,
        string? schema
    ) => string.Equals(table.Name, name, StringComparison.Ordinal)
        && string.Equals(table.Schema, schema, StringComparison.Ordinal);
}
