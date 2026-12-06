namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlUpdateSqlGenerator
{
    /// <summary>
    /// Consolidates compatible inserts and reads generated values through native RETURNING
    /// or a physical-key-correlated result set when a transaction can protect both statements.
    /// </summary>
    public ResultSetMapping AppendBulkInsertOperation(
        StringBuilder commandStringBuilder,
        IReadOnlyList<IReadOnlyModificationCommand> modificationCommands,
        int commandPosition,
        out bool requiresTransaction
    ) => AppendBulkInsertOperation(
        commandStringBuilder,
        modificationCommands,
        commandPosition,
        allowKeyedReadback: true,
        out requiresTransaction);

    /// <summary>
    /// Emits a consolidated insert only when its generated-value correlation and
    /// transaction requirements are satisfied by the current batch.
    /// </summary>
    public ResultSetMapping AppendBulkInsertOperation(
        StringBuilder commandStringBuilder,
        IReadOnlyList<IReadOnlyModificationCommand> modificationCommands,
        int commandPosition,
        bool allowKeyedReadback,
        out bool requiresTransaction
    )
    {
        ArgumentNullException.ThrowIfNull(commandStringBuilder);
        ArgumentNullException.ThrowIfNull(modificationCommands);

        if (modificationCommands.Count == 1)
        {
            return AppendInsertOperation(
                commandStringBuilder,
                modificationCommands[0],
                commandPosition,
                out requiresTransaction);
        }

        var firstModifications = modificationCommands[0].ColumnModifications;
        var readOperations = CreateOperations(firstModifications, OperationKind.Read);
        var writeOperations = CreateOperations(
            firstModifications,
            OperationKind.Write,
            out var reusableWriteOperations);

        if (readOperations.Count == 0)
        {
            return AppendInsertMultipleRowsInSingleStatementOperation(
                commandStringBuilder,
                modificationCommands,
                writeOperations,
                reusableWriteOperations,
                out requiresTransaction);
        }

        if (SupportsReturningClause())
        {
            return AppendBulkInsertReturningOperation(
                commandStringBuilder,
                modificationCommands,
                writeOperations,
                readOperations,
                reusableWriteOperations,
                out requiresTransaction);
        }

        if (allowKeyedReadback && CanUseKeyedReadback(modificationCommands))
        {
            return AppendBulkInsertKeyedReadbackOperation(
                commandStringBuilder,
                modificationCommands,
                writeOperations,
                readOperations,
                reusableWriteOperations,
                out requiresTransaction);
        }

        // WHY: Generated or temporary keys, triggers and unsafe physical mappings cannot
        // correlate a multirow insert reliably. The existing per-row path retains its semantics.
        requiresTransaction = modificationCommands.Count > 1;
        var modificationCount = modificationCommands.Count;

        // WHY: Index the stable fallback-command list without allocating an interface enumerator.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var modificationIndex = 0; modificationIndex < modificationCount; modificationIndex++)
        {
            var modification = modificationCommands[modificationIndex];

            AppendInsertOperation(
                commandStringBuilder,
                modification,
                commandPosition,
                out var localRequiresTransaction);

            requiresTransaction = requiresTransaction || localRequiresTransaction;
        }

        return ResultSetMapping.LastInResultSet;
    }

    /// <summary>
    /// Emits a single <c>INSERT INTO t (cols) VALUES (...),(...),(...);</c> statement for
    /// write-only batches. <see cref="ResultSetMapping.NoResults" /> because the caller
    /// already knows the row count and no server-generated columns need to come back.
    /// </summary>
    private ResultSetMapping AppendInsertMultipleRowsInSingleStatementOperation(
        StringBuilder commandStringBuilder,
        IReadOnlyList<IReadOnlyModificationCommand> modificationCommands,
        IReadOnlyList<IColumnModification> writeOperations,
        IColumnModification[]? reusableWriteOperations,
        out bool requiresTransaction
    )
    {
        var name = modificationCommands[0].TableName;
        var schema = modificationCommands[0].Schema;

        AppendInsertCommandHeader(commandStringBuilder, name, schema, writeOperations);
        AppendValuesHeader(commandStringBuilder, writeOperations);
        AppendValues(commandStringBuilder, name, schema, writeOperations);

        // WHY: The first row is already emitted; index remaining commands without a Skip iterator.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 1; index < modificationCommands.Count; index++)
        {
            commandStringBuilder
                .Append(',')
                .AppendLine();

            var currentWriteOperations =
                modificationCommands[index].ColumnModifications;

            if (reusableWriteOperations is not null)
            {
                PopulateOperations(
                    modificationCommands[index].ColumnModifications,
                    reusableWriteOperations,
                    OperationKind.Write);

                currentWriteOperations = reusableWriteOperations;
            }

            AppendValues(
                commandStringBuilder,
                name,
                schema,
                currentWriteOperations);
        }

        commandStringBuilder
            .Append(SqlGenerationHelper.StatementTerminator)
            .AppendLine();

        requiresTransaction = false;
        return ResultSetMapping.NoResults;
    }

    /// <summary>
    /// MariaDB 10.5+ multi-row INSERT with RETURNING: collapses a multi-row write +
    /// per-row read-back into a single statement whose result set contains one row per
    /// inserted row, in INSERT order. Returns <see cref="ResultSetMapping.NotLastInResultSet" />;
    /// <see cref="MySqlModificationCommandBatch.ApplyPendingBulkInsertCommands" /> flips
    /// the last command's mapping to <see cref="ResultSetMapping.LastInResultSet" /> so the
    /// batch reader consumes N rows from one result set, each propagated to the
    /// corresponding command in INSERT order.
    /// </summary>
    private ResultSetMapping AppendBulkInsertReturningOperation(
        StringBuilder commandStringBuilder,
        IReadOnlyList<IReadOnlyModificationCommand> modificationCommands,
        IReadOnlyList<IColumnModification> writeOperations,
        IReadOnlyList<IColumnModification> readOperations,
        IColumnModification[]? reusableWriteOperations,
        out bool requiresTransaction
    )
    {
        var name = modificationCommands[0].TableName;
        var schema = modificationCommands[0].Schema;

        AppendInsertCommandHeader(commandStringBuilder, name, schema, writeOperations);
        AppendValuesHeader(commandStringBuilder, writeOperations);
        AppendValues(commandStringBuilder, name, schema, writeOperations);

        // WHY: Start after the emitted first row and preserve RETURNING batch order without a Skip iterator.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 1; index < modificationCommands.Count; index++)
        {
            commandStringBuilder
                .Append(',')
                .AppendLine();

            var currentWriteOperations = modificationCommands[index].ColumnModifications;
            if (reusableWriteOperations is not null)
            {
                PopulateOperations(
                    modificationCommands[index].ColumnModifications,
                    reusableWriteOperations,
                    OperationKind.Write);

                currentWriteOperations = reusableWriteOperations;
            }

            AppendValues(
                commandStringBuilder,
                name,
                schema,
                currentWriteOperations);
        }

        commandStringBuilder.AppendLine();
        commandStringBuilder.Append("RETURNING ");

        // WHY: Emit read columns and separators together in the exact order expected by result propagation.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < readOperations.Count; index++)
        {
            if (index > 0)
            {
                commandStringBuilder.Append(", ");
            }

            SqlGenerationHelper.DelimitIdentifier(commandStringBuilder, readOperations[index].ColumnName);
        }

        commandStringBuilder.AppendLine(SqlGenerationHelper.StatementTerminator);
        requiresTransaction = false;
        return ResultSetMapping.NotLastInResultSet;
    }

    /// <summary>
    /// MariaDB 10.5+ INSERT ... RETURNING: collapses the standard EF Core
    /// INSERT + SELECT LAST_INSERT_ID round-trip pair into a single statement
    /// whose result set carries the generated columns (auto-increment, computed,
    /// trigger-modified). Reads the columns to project from
    /// <see cref="IReadOnlyModificationCommand.ColumnModifications" /> -- every
    /// column that the database produces (IsRead) is emitted in the RETURNING
    /// list in declaration order.
    /// </summary>
    private ResultSetMapping AppendInsertReturningOperation(
        StringBuilder commandStringBuilder,
        IReadOnlyModificationCommand command,
        out bool requiresTransaction
    )
    {
        var writeColumns = CreateOperations(command.ColumnModifications, OperationKind.Write);
        var readColumns = CreateOperations(command.ColumnModifications, OperationKind.Read);
        var conditionColumns = CreateOperations(command.ColumnModifications, OperationKind.Condition);

        Debug.Assert(
            readColumns.Count > 0,
            "The caller routes write-only inserts before selecting the RETURNING path.");

        AppendInsertCommand(
            commandStringBuilder,
            command.TableName,
            command.Schema,
            writeColumns,
            conditionColumns);

        // Strip the trailing terminator the base AppendInsertCommand wrote so we can
        // splice in the RETURNING clause before the statement terminator.
        TrimTrailingStatementTerminator(commandStringBuilder);

        commandStringBuilder.AppendLine();
        commandStringBuilder.Append("RETURNING ");

        // WHY: The index preserves physical read-column order and controls RETURNING separators in one pass.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < readColumns.Count; index++)
        {
            if (index > 0)
            {
                commandStringBuilder.Append(", ");
            }

            SqlGenerationHelper.DelimitIdentifier(commandStringBuilder, readColumns[index].ColumnName);
        }

        commandStringBuilder.AppendLine(SqlGenerationHelper.StatementTerminator);
        requiresTransaction = false;
        return ResultSetMapping.LastInResultSet;
    }

    private static bool HasReadOperations(
        IReadOnlyList<IColumnModification> modifications
    )
    {
        // WHY: Keep the early-exit scan over stable descriptors free of interface enumerators and LINQ delegates.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < modifications.Count; index++)
        {
            if (modifications[index].IsRead)
            {
                return true;
            }
        }

        return false;
    }

    private bool SupportsReturningClause()
    {
        var profile = _singletonOptions.Profile
            ?? throw new InvalidOperationException(
                "The MySQL update SQL generator requires an initialized provider profile.");

        return profile.GetSupport(ProviderCapability.ReturningClause) == ProviderSupportStatus.Native;
    }

    private static IReadOnlyList<IColumnModification> CreateOperations(
        IReadOnlyList<IColumnModification> modifications,
        OperationKind kind
    ) => CreateOperations(modifications, kind, out _);

    private static IReadOnlyList<IColumnModification> CreateOperations(
        IReadOnlyList<IColumnModification> modifications,
        OperationKind kind,
        out IColumnModification[]? reusableOperations
    )
    {
        var operationCount = 0;

        // WHY: Count matching descriptors without iterator allocations before choosing reuse or an exact buffer.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < modifications.Count; index++)
        {
            if (IsOperation(modifications[index], kind))
            {
                operationCount++;
            }
        }

        if (operationCount == modifications.Count)
        {
            reusableOperations = null;
            return modifications;
        }

        reusableOperations = operationCount == 0
            ? []
            : new IColumnModification[operationCount];

        if (operationCount != 0)
        {
            PopulateOperations(modifications, reusableOperations, kind);
        }

        return reusableOperations;
    }

    private static void PopulateOperations(
        IReadOnlyList<IColumnModification> modifications,
        IColumnModification[] destination,
        OperationKind kind
    )
    {
        var destinationIndex = 0;

        // WHY: Fill the reusable buffer in descriptor order without a filtered intermediate collection.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < modifications.Count; index++)
        {
            var modification = modifications[index];

            if (IsOperation(modification, kind))
            {
                if (destinationIndex == destination.Length)
                {
                    throw new InvalidOperationException("Modification command shapes do not match.");
                }

                destination[destinationIndex++] = modification;
            }
        }

        if (destinationIndex != destination.Length)
        {
            throw new InvalidOperationException("Modification command shapes do not match.");
        }
    }

    private static bool IsOperation(
        IColumnModification modification,
        OperationKind kind
    ) => kind switch
    {
        OperationKind.Read => modification.IsRead,
        OperationKind.Write => modification.IsWrite,
        OperationKind.Condition => modification.IsCondition,
        _ => throw new UnreachableException(),
    };

    private enum OperationKind
    {
        Read,
        Write,
        Condition,
    }
}
