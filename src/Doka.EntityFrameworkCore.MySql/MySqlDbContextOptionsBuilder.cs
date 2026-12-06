namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Provides access to provider-specific configuration options for <c>UseMySql(...)</c>.
/// </summary>
public sealed class MySqlDbContextOptionsBuilder
    : RelationalDbContextOptionsBuilder<MySqlDbContextOptionsBuilder, MySqlOptionsExtension>
{
    /// <summary>
    /// Creates a provider builder over the supplied EF Core options builder.
    /// </summary>
    /// <param name="optionsBuilder">The core options builder to configure.</param>
    public MySqlDbContextOptionsBuilder(
        DbContextOptionsBuilder optionsBuilder
    ) : base(optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);
    }

    internal DbContextOptionsBuilder InfrastructureOptionsBuilder => OptionsBuilder;

    /// <summary>
    /// Opts into the provider execution strategy, which retries failures it classifies as transient.
    /// </summary>
    /// <param name="maxRetryCount">The maximum number of retry attempts.</param>
    /// <param name="maxRetryDelay">The maximum delay between retry attempts.</param>
    /// <returns>The current builder instance.</returns>
    public MySqlDbContextOptionsBuilder EnableRetryOnFailure(
        int maxRetryCount = MySqlRetryOptions.DefaultMaxRetryCount,
        TimeSpan? maxRetryDelay = null
    ) => WithOption(currentExtension =>
        currentExtension.WithRetryOptions(MySqlRetryOptions.Create(maxRetryCount, maxRetryDelay)));

    /// <summary>
    /// Configures the default provider-level GUID storage format.
    /// </summary>
    /// <param name="format">The default GUID storage format.</param>
    /// <returns>The current builder instance.</returns>
    /// <remarks>
    /// <see cref="MySqlGuidFormat.Uuid" /> selects MariaDB's native
    /// <c>uuid</c> type for new models on MariaDB 10.7 or later. It does not
    /// convert existing GUID columns or change the default <see cref="MySqlGuidFormat.Binary16" />.
    /// </remarks>
    public MySqlDbContextOptionsBuilder DefaultGuidFormat(
        MySqlGuidFormat format
    ) => Enum.IsDefined(format)
        ? WithOption(currentExtension => currentExtension.WithDefaultGuidFormat(format))
        : throw new ArgumentOutOfRangeException(nameof(format));

    /// <summary>
    /// Configures a fallback database character set for models without an explicit character set.
    /// </summary>
    /// <param name="charSet">The character-set identifier, or <see langword="null" /> to remove this fallback.</param>
    /// <returns>The current builder instance.</returns>
    /// <remarks>
    /// Explicit model, table and column settings and specialized type contracts retain precedence.
    /// This option affects model and migration defaults; it does not change connection encoding,
    /// convert existing columns or rewrite historical migrations.
    /// </remarks>
    public MySqlDbContextOptionsBuilder DefaultCharSet(
        string? charSet
    ) => WithOption(currentExtension => currentExtension.WithDefaultCharSet(charSet));

    /// <summary>
    /// Configures a fallback database collation for models without an explicit collation.
    /// </summary>
    /// <param name="collation">The collation identifier, or <see langword="null" /> to remove this fallback.</param>
    /// <returns>The current builder instance.</returns>
    /// <remarks>
    /// Explicit model, table and column settings retain precedence, including MariaDB JSON's
    /// binary collation. The final charset/collation option pair must be compatible. Removing
    /// this option does not remove an explicit model setting or select an inferred server default.
    /// </remarks>
    public MySqlDbContextOptionsBuilder DefaultCollation(
        string? collation
    ) => WithOption(currentExtension => currentExtension.WithDefaultCollation(collation));

    /// <summary>
    /// Requires every connection used by this context to support server-side
    /// user-defined variables.
    /// </summary>
    /// <remarks>
    /// Doka enables the connector capability when it owns the connection
    /// string. Caller-owned <see cref="DbConnection" /> and
    /// <see cref="MySqlDataSource" /> instances must already specify
    /// <c>AllowUserVariables=true</c>; Doka validates them without mutation or
    /// reconstruction.
    /// </remarks>
    /// <returns>The current builder instance.</returns>
    /// <exception cref="InvalidOperationException">
    /// The configured caller-owned connection does not support user-defined
    /// variables or violates another required Doka connection contract.
    /// </exception>
    public MySqlDbContextOptionsBuilder RequireUserVariables()
    {
        try
        {
            return WithOption(currentExtension => currentExtension.WithUserVariablesRequired());
        }
        catch (MySqlConnectionContractException exception)
        {
            var extension = OptionsBuilder.Options.FindExtension<MySqlOptionsExtension>()
                ?? new MySqlOptionsExtension();

            extension.LogInvalidConfiguration(OptionsBuilder.Options, exception.Reason);
            throw;
        }
    }

    /// <summary>
    /// Configures the default command timeout (in seconds) the provider applies to every
    /// command it issues, including reads, writes, migrations, and the migration advisory
    /// lock acquire. The runtime translates the value via MySqlConnector's
    /// <c>DefaultCommandTimeout</c> connection-string parameter.
    /// </summary>
    /// <param name="commandTimeout">Command timeout in seconds; must be positive.</param>
    /// <returns>The current builder instance.</returns>
    public MySqlDbContextOptionsBuilder CommandTimeout(
        int commandTimeout
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(commandTimeout);
        return WithOption(currentExtension =>
            (MySqlOptionsExtension)currentExtension.WithCommandTimeout(commandTimeout));
    }

    /// <summary>
    /// Configures the maximum number of statements the provider packs into a single
    /// modification-command batch. The MySQL hard ceiling is 65535 placeholders + the
    /// negotiated <c>max_allowed_packet</c>; the provider further splits batches per
    /// <see cref="MySqlEventId.BulkInsertParameterCountCapped" /> when either ceiling
    /// would be exceeded.
    /// </summary>
    /// <param name="maxBatchSize">Maximum number of statements per batch; must be positive.</param>
    /// <returns>The current builder instance.</returns>
    public override MySqlDbContextOptionsBuilder MaxBatchSize(
        int maxBatchSize
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBatchSize);
        return WithOption(currentExtension =>
            (MySqlOptionsExtension)currentExtension.WithMaxBatchSize(maxBatchSize));
    }

    /// <summary>
    /// Configures the minimum number of statements that must accumulate before the
    /// provider flushes a modification-command batch. Values smaller than this
    /// threshold fall back to per-command execution.
    /// </summary>
    /// <param name="minBatchSize">Minimum number of statements per batch; must be positive.</param>
    /// <returns>The current builder instance.</returns>
    public override MySqlDbContextOptionsBuilder MinBatchSize(
        int minBatchSize
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minBatchSize);
        return WithOption(currentExtension =>
            (MySqlOptionsExtension)currentExtension.WithMinBatchSize(minBatchSize));
    }

    /// <summary>
    /// Configures the migrations history table the provider creates and reads to track
    /// applied migrations. The schema is retained for compatibility with EF Core's
    /// relational contract. Because MySQL and MariaDB cannot implement database-local
    /// schema semantics, history-repository initialization diagnoses and rejects a
    /// non-empty schema before any migration SQL is executed.
    /// </summary>
    /// <param name="tableName">The history table name; must not be null or whitespace.</param>
    /// <param name="schema">The optional relational schema value to validate at runtime.</param>
    /// <returns>The current builder instance.</returns>
    public override MySqlDbContextOptionsBuilder MigrationsHistoryTable(
        string tableName,
        string? schema = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);

        return WithOption(currentExtension =>
        {
            var withTable = (MySqlOptionsExtension)currentExtension.WithMigrationsHistoryTableName(tableName);
            return (MySqlOptionsExtension)withTable.WithMigrationsHistoryTableSchema(schema);
        });
    }

    /// <summary>
    /// Configures the default <see cref="QuerySplittingBehavior" /> the provider applies
    /// to queries with collection includes. The EF Core default is
    /// <see cref="QuerySplittingBehavior.SingleQuery" />; consumers that prefer per-include
    /// round-trips opt into <see cref="QuerySplittingBehavior.SplitQuery" /> here once
    /// rather than per query call.
    /// </summary>
    /// <param name="querySplittingBehavior">The query splitting behavior to apply.</param>
    /// <returns>The current builder instance.</returns>
    public override MySqlDbContextOptionsBuilder UseQuerySplittingBehavior(
        QuerySplittingBehavior querySplittingBehavior
    )
    {
        if (!Enum.IsDefined(querySplittingBehavior))
        {
            throw new ArgumentOutOfRangeException(nameof(querySplittingBehavior));
        }

        return WithOption(currentExtension =>
            (MySqlOptionsExtension)currentExtension.WithUseQuerySplittingBehavior(querySplittingBehavior));
    }
}
