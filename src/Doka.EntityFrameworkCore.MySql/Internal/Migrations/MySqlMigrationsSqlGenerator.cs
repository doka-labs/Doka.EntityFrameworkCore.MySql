namespace Doka.EntityFrameworkCore.MySql;

internal sealed partial class MySqlMigrationsSqlGenerator : MigrationsSqlGenerator
{
    private const string PreviousDdlCommentSqlModeVariable = "@__doka_previous_sql_mode";
    private readonly MySqlMigrationFeatureSet _migrationFeatures;
    private readonly MySqlSingletonOptions _mySqlSingletonOptions;
    private readonly MySqlMigrationOperationHandlerRegistry _operationHandlerRegistry;
    private DdlCommentSqlModeCommands? _ddlCommentSqlModeCommands;
    private int _operationOrdinal = -1;

    public MySqlMigrationsSqlGenerator(
        MigrationsSqlGeneratorDependencies dependencies,
        IEnumerable<ISingletonOptions> singletonOptions,
        IEnumerable<IMySqlMigrationOperationHandler>? operationHandlers = null
    ) : base(CreateMigrationDependencies(dependencies))
    {
        ArgumentNullException.ThrowIfNull(singletonOptions);

        _mySqlSingletonOptions = singletonOptions
            .OfType<MySqlSingletonOptions>()
            .Single();

        _migrationFeatures = new MySqlMigrationFeatureSet(Profile);

        try
        {
            _operationHandlerRegistry = new MySqlMigrationOperationHandlerRegistry(
                operationHandlers ?? []);
        }
        catch (MySqlMigrationOperationHandlerException exception)
        {
            MySqlLoggerMessages.InvalidMigrationOperationHandlerRegistration(
                Dependencies.MigrationsLogger.Logger,
                exception);

            var operationType = exception.OperationType;
            var tags = CreateHandlerMetricTags(
                exception.HandlerId ?? "unknown",
                operationType,
                "default",
                "invalid_registration",
                Profile.Engine.Family,
                exception.FailureCode.ToString());

            MySqlMeter.MigrationOperationHandlerContractViolationsTotal.Add(1, tags);

            throw;
        }
    }

    private ProviderProfile Profile => _mySqlSingletonOptions.Profile
        ?? throw new InvalidOperationException(
            "The provider profile must be initialized before migration SQL generation.");

    private MySqlServerVersion ServerVersion => _mySqlSingletonOptions.ServerVersion
        ?? throw new InvalidOperationException(
            "The server version must be initialized before migration SQL generation.");

    private static MigrationsSqlGeneratorDependencies CreateMigrationDependencies(
        MigrationsSqlGeneratorDependencies dependencies
    )
    {
        ArgumentNullException.ThrowIfNull(dependencies);

        if (dependencies.CommandBuilderFactory is not MySqlRelationalCommandBuilderFactory providerFactory)
        {
            return dependencies;
        }

        // WHY: Migration commands never carry query rental policies. The complete
        // 256-scope allocation control measures avoidable typed-command wrappers here;
        // a local dependency copy keeps EF's redaction and custom/global query factories intact.
        return dependencies with
        {
            CommandBuilderFactory = providerFactory.CreateMigrationCommandBuilderFactory(),
        };
    }

    private string DelimitMigrationIdentifier(
        string identifier
    ) => Dependencies.SqlGenerationHelper.DelimitIdentifier(identifier);

    private string DelimitMigrationIdentifier(
        string identifier,
        string? schema
    ) => Dependencies.SqlGenerationHelper.DelimitIdentifier(identifier, schema);

    private void AppendDdlCommentSqlModeScopeStart(
        MigrationCommandListBuilder builder
    ) => GetProviderCommandBuilder(builder)
        .BeginProviderScope(
            GetDdlCommentSqlModeCommands()
                .Setup);

    private void AppendDdlCommentSqlModeScopeEnd(
        MigrationCommandListBuilder builder
    ) => GetProviderCommandBuilder(builder)
        .CompleteProviderScope(
            GetDdlCommentSqlModeCommands()
                .Cleanup);

    private DdlCommentSqlModeCommands GetDdlCommentSqlModeCommands()
    {
        var commands = _ddlCommentSqlModeCommands;
        if (commands is not null)
        {
            return commands;
        }

        var terminator = Dependencies.SqlGenerationHelper.StatementTerminator;
        var newLine = Environment.NewLine;
        var created = new DdlCommentSqlModeCommands(
            [
                // The server executes MySQL-family executable comments, while
                // MySqlConnector's parameter parser leaves their contents alone.
                // This keeps generated script text independent of AllowUserVariables.
                "/*! SET "
                + PreviousDdlCommentSqlModeVariable
                + " = @@SESSION.sql_mode */"
                + terminator
                + newLine,
                "/*! SET SESSION sql_mode = IF("
                + "FIND_IN_SET('NO_BACKSLASH_ESCAPES', @@SESSION.sql_mode), "
                + "@@SESSION.sql_mode, "
                + "CONCAT_WS(',', NULLIF(@@SESSION.sql_mode, ''), 'NO_BACKSLASH_ESCAPES')) */"
                + terminator
                + newLine,
            ],
            [
                "/*! SET SESSION sql_mode = "
                + PreviousDdlCommentSqlModeVariable
                + " */"
                + terminator
                + newLine,
            ]);

        return Interlocked.CompareExchange(ref _ddlCommentSqlModeCommands, created, null) ?? created;
    }

    private static MySqlMigrationCommandListBuilder GetProviderCommandBuilder(
        MigrationCommandListBuilder builder
    ) => builder as MySqlMigrationCommandListBuilder
        ?? throw new InvalidOperationException(
            "The Doka migrations generator requires its provider-owned command builder.");

    private static bool RequiresDdlCommentSqlModeScope(
        string? comment
    ) => comment?.Contains('\\') == true;

    private static bool RequiresDdlCommentSqlModeScope(
        CreateTableOperation operation
    ) => RequiresDdlCommentSqlModeScope(operation.Comment)
        || operation.Columns.Any(column => RequiresDdlCommentSqlModeScope(column.Comment));

    private sealed class DdlCommentSqlModeCommands
    {
        /// <summary>Initializes the immutable dependencies for this operation.</summary>
        public DdlCommentSqlModeCommands(
            IReadOnlyList<string> setup,
            IReadOnlyList<string> cleanup
        )
        {
            Setup = setup;
            Cleanup = cleanup;
        }

        public IReadOnlyList<string> Setup { get; }

        public IReadOnlyList<string> Cleanup { get; }
    }
}
