namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Emits MySQL-family update SQL. Compatible inserts share a multirow VALUES list;
/// MariaDB uses native RETURNING, while MySQL correlates generated values through
/// stable physical primary keys and an explicit row ordinal. Unsafe key or trigger
/// contracts retain the existing per-row insert/readback protocol when their keys
/// are known or generated through AUTO_INCREMENT.
/// </summary>
internal sealed partial class MySqlUpdateSqlGenerator : UpdateAndSelectSqlGenerator
{
    private readonly MySqlSingletonOptions _singletonOptions;
    private readonly RelationalTypeMapping _stringTypeMapping;

    public MySqlUpdateSqlGenerator(
        UpdateSqlGeneratorDependencies dependencies,
        IEnumerable<ISingletonOptions> singletonOptions
    ) : base(dependencies)
    {
        ArgumentNullException.ThrowIfNull(singletonOptions);

        _singletonOptions = singletonOptions
            .OfType<MySqlSingletonOptions>()
            .Single();

        _stringTypeMapping = dependencies.TypeMappingSource.FindMapping(typeof(string))
            ?? throw new InvalidOperationException(
                "The MySQL update SQL generator requires a string type mapping.");
    }

    /// <inheritdoc />
    /// <remarks>
    /// MySQL-family engines use the active database as the provider schema
    /// boundary, so an EF schema must not become a database qualifier.
    /// </remarks>
    public override string GenerateNextSequenceValueOperation(
        string name,
        string? schema
    ) => base.GenerateNextSequenceValueOperation(name, schema: null);

    /// <inheritdoc />
    public override ResultSetMapping AppendInsertOperation(
        StringBuilder commandStringBuilder,
        IReadOnlyModificationCommand command,
        int commandPosition,
        out bool requiresTransaction
    )
    {
        ArgumentNullException.ThrowIfNull(commandStringBuilder);
        ArgumentNullException.ThrowIfNull(command);

        if (!HasReadOperations(command.ColumnModifications))
        {
            var writeOperations = CreateOperations(command.ColumnModifications, OperationKind.Write);

            AppendInsertCommand(
                commandStringBuilder,
                command.TableName,
                command.Schema,
                writeOperations,
                Array.Empty<IColumnModification>());

            requiresTransaction = false;
            return ResultSetMapping.NoResults;
        }

        if (SupportsReturningClause())
        {
            return AppendInsertReturningOperation(commandStringBuilder, command, out requiresTransaction);
        }

        ValidateGeneratedKeyReadback(command);

        return base.AppendInsertOperation(commandStringBuilder, command, commandPosition, out requiresTransaction);
    }

    /// <inheritdoc />
    protected override void AppendInsertCommandHeader(
        StringBuilder commandStringBuilder,
        string name,
        string? schema,
        IReadOnlyList<IColumnModification> operations
    )
    {
        base.AppendInsertCommandHeader(commandStringBuilder, name, schema, operations);

        // MySQL-family engines represent an insert containing only generated
        // columns with an explicit empty column list and an empty value tuple.
        // The relational default, `DEFAULT VALUES`, is not valid MySQL syntax.
        if (operations.Count == 0)
        {
            commandStringBuilder.Append(" ()");
        }
    }

    /// <inheritdoc />
    protected override void AppendValuesHeader(
        StringBuilder commandStringBuilder,
        IReadOnlyList<IColumnModification> operations
    )
    {
        if (operations.Count == 0)
        {
            commandStringBuilder
                .AppendLine()
                .Append("VALUES ");

            return;
        }

        base.AppendValuesHeader(commandStringBuilder, operations);
    }

    /// <inheritdoc />
    protected override void AppendValues(
        StringBuilder commandStringBuilder,
        string name,
        string? schema,
        IReadOnlyList<IColumnModification> operations
    )
    {
        if (operations.Count == 0)
        {
            commandStringBuilder.Append("()");
            return;
        }

        commandStringBuilder.Append('(');

        // WHY: The ordinal controls value separators in the same pass that validates each write operation.
        // ReSharper disable once ForCanBeConvertedToForeach
        // ReSharper disable once LoopCanBeConvertedToQuery
        for (var index = 0; index < operations.Count; index++)
        {
            if (index > 0)
            {
                commandStringBuilder.Append(", ");
            }

            var operation = operations[index];
            if (!operation.IsWrite)
            {
                commandStringBuilder.Append("DEFAULT");
            }
            else if (operation.UseCurrentValueParameter)
            {
                SqlGenerationHelper.GenerateParameterNamePlaceholder(
                    commandStringBuilder,
                    operation.ParameterName!);
            }
            else
            {
                AppendSqlLiteral(commandStringBuilder, operation, name, schema);
            }
        }

        commandStringBuilder.Append(')');
    }

    /// <summary>
    /// Emits a partial JSON document update when EF supplies a non-root
    /// <see cref="IColumnModification.JsonPath" />. Scalar properties remain
    /// relational values so MySQL-family engines preserve their JSON scalar
    /// type. Serialized objects and collections pass through
    /// <c>JSON_EXTRACT(value, '$')</c> so <c>JSON_SET</c> inserts JSON instead
    /// of quoting the serialized document as a string.
    /// </summary>
    protected override void AppendUpdateColumnValue(
        ISqlGenerationHelper updateSqlGeneratorHelper,
        IColumnModification columnModification,
        StringBuilder stringBuilder,
        string name,
        string? schema
    )
    {
        if (columnModification.JsonPath is null or { IsRoot: true })
        {
            base.AppendUpdateColumnValue(updateSqlGeneratorHelper, columnModification, stringBuilder, name, schema);
            return;
        }

        stringBuilder.Append("JSON_SET(");
        updateSqlGeneratorHelper.DelimitIdentifier(stringBuilder, columnModification.ColumnName);
        stringBuilder.Append(", ");
        var jsonPathBuilder = new StringBuilder();
        columnModification.JsonPath.AppendTo(jsonPathBuilder);
        stringBuilder.Append(_stringTypeMapping.GenerateSqlLiteral(jsonPathBuilder.ToString()));
        stringBuilder.Append(", ");

        if (columnModification.Property is { IsPrimitiveCollection: false })
        {
            base.AppendUpdateColumnValue(updateSqlGeneratorHelper, columnModification, stringBuilder, name, schema);
        }
        else
        {
            stringBuilder.Append("JSON_EXTRACT(");
            base.AppendUpdateColumnValue(updateSqlGeneratorHelper, columnModification, stringBuilder, name, schema);
            stringBuilder.Append(", '$')");
        }

        stringBuilder.Append(')');
    }

    private void TrimTrailingStatementTerminator(
        StringBuilder commandStringBuilder
    )
    {
        var terminator = SqlGenerationHelper.StatementTerminator;
        while (commandStringBuilder.Length > 0)
        {
            var last = commandStringBuilder[^1];
            if (last is '\r' or '\n')
            {
                commandStringBuilder.Length--;
                continue;
            }

            break;
        }

        Debug.Assert(
            commandStringBuilder.Length >= terminator.Length,
            "AppendInsertCommand must emit a statement terminator before RETURNING is appended.");

        var existingTerminator = commandStringBuilder.ToString(
            commandStringBuilder.Length - terminator.Length,
            terminator.Length);

        if (existingTerminator == terminator)
        {
            commandStringBuilder.Length -= terminator.Length;
        }
    }

    protected override void AppendIdentityWhereCondition(
        StringBuilder commandStringBuilder,
        IColumnModification columnModification
    )
    {
        ArgumentNullException.ThrowIfNull(commandStringBuilder);
        ArgumentNullException.ThrowIfNull(columnModification);

        SqlGenerationHelper.DelimitIdentifier(commandStringBuilder, columnModification.ColumnName);

        // EF routes omitted read-key predicates through this hook. A literal
        // default is known but is not an identity; include it in the complete key.
        if (!IsIdentityColumn(columnModification)
            && TryGetLiteralGeneratedKeyValue(columnModification, out var defaultValue))
        {
            var mapping = columnModification.TypeMapping
                ?? Dependencies.TypeMappingSource.GetMapping(columnModification.Property!);

            commandStringBuilder
                .Append(" = ")
                .Append(mapping.GenerateSqlLiteral(defaultValue));
        }
        else
        {
            commandStringBuilder.Append(" = LAST_INSERT_ID()");
        }
    }

    /// <inheritdoc />
    protected override bool IsIdentityOperation(
        IColumnModification modification
    ) => IsIdentityColumn(modification) || TryGetLiteralGeneratedKeyValue(modification, out _);

    internal static bool IsIdentityColumn(
        IColumnModification modification
    ) => modification is { IsKey: true, IsRead: true, IsWrite: false }
        && (modification.Property is null
            || modification.Property.GetMySqlValueGenerationStrategy() == MySqlValueGenerationStrategy.AutoIncrement
            || modification.Property.ValueGenerated == ValueGenerated.Never);

    protected override void AppendRowsAffectedWhereCondition(
        StringBuilder commandStringBuilder,
        int expectedRowsAffected
    )
    {
        ArgumentNullException.ThrowIfNull(commandStringBuilder);

        commandStringBuilder.Append("ROW_COUNT() = ");
        commandStringBuilder.Append(expectedRowsAffected.ToString(CultureInfo.InvariantCulture));
    }

    protected override ResultSetMapping AppendSelectAffectedCountCommand(
        StringBuilder commandStringBuilder,
        string name,
        string? schema,
        int commandPosition
    )
    {
        ArgumentNullException.ThrowIfNull(commandStringBuilder);

        commandStringBuilder
            .Append("SELECT ROW_COUNT()")
            .AppendLine(SqlGenerationHelper.StatementTerminator)
            .AppendLine();

        return ResultSetMapping.LastInResultSet | ResultSetMapping.ResultSetWithRowsAffectedOnly;
    }

    /// <inheritdoc />
    public override void PrependEnsureAutocommit(
        StringBuilder commandStringBuilder
    )
    {
        ArgumentNullException.ThrowIfNull(commandStringBuilder);

        commandStringBuilder.Insert(
            0,
            $"SET AUTOCOMMIT = 1{SqlGenerationHelper.StatementTerminator}" + Environment.NewLine);
    }
}
