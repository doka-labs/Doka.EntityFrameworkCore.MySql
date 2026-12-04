namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlUpdateSqlGenerator
{
    /// <inheritdoc />
    public override ResultSetMapping AppendStoredProcedureCall(
        StringBuilder commandStringBuilder,
        IReadOnlyModificationCommand command,
        int commandPosition,
        out bool requiresTransaction
    )
    {
        ArgumentNullException.ThrowIfNull(commandStringBuilder);
        ArgumentNullException.ThrowIfNull(command);

        var storedProcedure = command.StoreStoredProcedure
            ?? throw new InvalidOperationException("A stored-procedure call requires stored-procedure metadata.");

        if (storedProcedure.ReturnValue is not null)
        {
            throw new InvalidOperationException(
                "MySQL-family stored procedures do not expose a return-value "
                + "channel compatible with EF Core's stored-procedure mapping.");
        }

        var outputModifications = command
            .ColumnModifications
            .Where(static modification => modification.Column is IStoreStoredProcedureParameter
            {
                Direction: ParameterDirection.Output or ParameterDirection.InputOutput,
            })
            .ToArray();

        AppendOutputVariableInitialization(commandStringBuilder, outputModifications);
        AppendProcedureCall(commandStringBuilder, command, storedProcedure);
        AppendOutputVariableSelect(commandStringBuilder, outputModifications);

        requiresTransaction = true;
        return GetStoredProcedureResultSetMapping(command, outputModifications);
    }

    /// <summary>Sets one session variable per output parameter before the call.</summary>
    private void AppendOutputVariableInitialization(
        StringBuilder commandStringBuilder,
        IColumnModification[] outputModifications
    )
    {
        foreach (var modification in outputModifications)
        {
            var parameter = (IStoreStoredProcedureParameter)modification.Column!;
            var commandParameterName = GetCommandParameterName(modification);

            commandStringBuilder.Append("SET ");
            SqlGenerationHelper.GenerateParameterNamePlaceholder(
                commandStringBuilder,
                GetOutputVariableName(commandParameterName));

            commandStringBuilder.Append(" = ");

            if (parameter.Direction == ParameterDirection.InputOutput)
            {
                SqlGenerationHelper.GenerateParameterNamePlaceholder(commandStringBuilder, commandParameterName);
            }
            else
            {
                commandStringBuilder.Append("NULL");
            }

            commandStringBuilder.AppendLine(SqlGenerationHelper.StatementTerminator);
        }
    }

    /// <summary>Writes the CALL statement with every procedure parameter in declaration order.</summary>
    private void AppendProcedureCall(
        StringBuilder commandStringBuilder,
        IReadOnlyModificationCommand command,
        IStoreStoredProcedure storedProcedure
    )
    {
        commandStringBuilder.Append("CALL ");
        SqlGenerationHelper.DelimitIdentifier(commandStringBuilder, storedProcedure.Name, storedProcedure.Schema);
        commandStringBuilder.Append('(');

        var first = true;
        var modifications = command.ColumnModifications;
        var modificationCount = modifications.Count;

        // WHY: Index the command's stable column list to avoid an enumerator during procedure generation.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var modificationIndex = 0; modificationIndex < modificationCount; modificationIndex++)
        {
            var modification = modifications[modificationIndex];

            if (modification.Column is not IStoreStoredProcedureParameter parameter)
            {
                continue;
            }

            if (!first)
            {
                commandStringBuilder.Append(", ");
            }

            first = false;
            var commandParameterName = GetCommandParameterName(modification);
            SqlGenerationHelper.GenerateParameterNamePlaceholder(
                commandStringBuilder,
                parameter.Direction.HasFlag(ParameterDirection.Output)
                    ? GetOutputVariableName(commandParameterName)
                    : commandParameterName);
        }

        commandStringBuilder
            .Append(')')
            .AppendLine(SqlGenerationHelper.StatementTerminator);
    }

    /// <summary>Reads the output variables back in one result set.</summary>
    private void AppendOutputVariableSelect(
        StringBuilder commandStringBuilder,
        IColumnModification[] outputModifications
    )
    {
        if (outputModifications.Length > 0)
        {
            commandStringBuilder.Append("SELECT ");

            // WHY: Use the output ordinal for separators while retaining the procedure's output order.
            // ReSharper disable once ForCanBeConvertedToForeach
            // ReSharper disable once LoopCanBeConvertedToQuery
            for (var index = 0; index < outputModifications.Length; index++)
            {
                if (index > 0)
                {
                    commandStringBuilder.Append(", ");
                }

                SqlGenerationHelper.GenerateParameterNamePlaceholder(
                    commandStringBuilder,
                    GetOutputVariableName(GetCommandParameterName(outputModifications[index])));
            }

            commandStringBuilder.AppendLine(SqlGenerationHelper.StatementTerminator);
        }
    }

    private static string GetCommandParameterName(
        IColumnModification modification
    ) => modification.UseOriginalValueParameter
        ? modification.OriginalParameterName!
        : modification.ParameterName!;

    private static string GetOutputVariableName(
        string commandParameterName
    ) => "_out_" + commandParameterName;

    private static ResultSetMapping GetStoredProcedureResultSetMapping(
        IReadOnlyModificationCommand command,
        IColumnModification[] outputModifications
    )
    {
        var storedProcedure = command.StoreStoredProcedure!;
        if (!storedProcedure.ResultColumns.Any()
            && outputModifications.Length == 0)
        {
            return ResultSetMapping.NoResults;
        }

        var onlyRowsAffected = storedProcedure.ResultColumns.Any()
            ? storedProcedure.ResultColumns.All(resultColumn => ReferenceEquals(
                resultColumn,
                command.RowsAffectedColumn))
            : outputModifications.All(modification => ReferenceEquals(modification.Column, command.RowsAffectedColumn));

        return ResultSetMapping.LastInResultSet
            | (onlyRowsAffected
                ? ResultSetMapping.ResultSetWithRowsAffectedOnly
                : ResultSetMapping.NoResults);
    }
}
