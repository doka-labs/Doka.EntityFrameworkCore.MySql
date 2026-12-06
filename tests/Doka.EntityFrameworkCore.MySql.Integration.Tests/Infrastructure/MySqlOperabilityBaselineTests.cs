namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies the operability baseline against representative live targets.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "DriverContract")]
public sealed class MySqlOperabilityBaselineTests
{
    private const string LongRunningBenchmarkSql = "SELECT BENCHMARK(50000000, SHA2('doka-phase3', 512)) AS Value";

    /// <summary>
    /// Verifies that command timeouts surface the provider timeout diagnostic without being treated as retries.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task Command_timeout_logs_timeout_exhaustion()
    {
        await VerifyCommandTimeoutAsync(
                IntegrationDatabaseTarget.MySql84,
                MySqlServerVersion.MySql(new Version(8, 4, 0)),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies the command-timeout diagnostic against MySQL 9.7.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public async Task MySql97_command_timeout_logs_timeout_exhaustion()
    {
        await VerifyCommandTimeoutAsync(
                IntegrationDatabaseTarget.MySql97,
                IntegrationTestEnvironment.GetServerVersion(IntegrationDatabaseTarget.MySql97),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies the command-timeout diagnostic against MariaDB 10.11.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public async Task MariaDb1011_command_timeout_logs_timeout_exhaustion()
    {
        await VerifyCommandTimeoutAsync(
                IntegrationDatabaseTarget.MariaDb1011,
                IntegrationTestEnvironment.GetServerVersion(IntegrationDatabaseTarget.MariaDb1011),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that MariaDB 11.4 surfaces the provider timeout diagnostic
    /// without being treated as a retry.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public async Task MariaDb114_command_timeout_logs_timeout_exhaustion()
    {
        await VerifyCommandTimeoutAsync(
                IntegrationDatabaseTarget.MariaDb114,
                MySqlServerVersion.MariaDb(new Version(11, 4, 0)),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that MariaDB 11.8 surfaces the provider timeout diagnostic without being treated as retries.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public async Task MariaDb118_command_timeout_logs_timeout_exhaustion()
    {
        await VerifyCommandTimeoutAsync(
                IntegrationDatabaseTarget.MariaDb118,
                MySqlServerVersion.MariaDb(new Version(11, 8, 0)),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies the command-timeout diagnostic against MariaDB 12.3.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public async Task MariaDb123_command_timeout_logs_timeout_exhaustion()
    {
        await VerifyCommandTimeoutAsync(
                IntegrationDatabaseTarget.MariaDb123,
                IntegrationTestEnvironment.GetServerVersion(IntegrationDatabaseTarget.MariaDb123),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that async cancellation honors the supplied token and emits a cancellation diagnostic.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task Cancellation_token_honors_driver_cancellation_and_logs_cancellation_path()
    {
        await VerifyCancellationAsync(
                IntegrationDatabaseTarget.MySql84,
                MySqlServerVersion.MySql(new Version(8, 4, 0)),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies driver cancellation and its diagnostic against MySQL 9.7.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public async Task MySql97_cancellation_token_honors_driver_cancellation_and_logs_cancellation_path()
    {
        await VerifyCancellationAsync(
                IntegrationDatabaseTarget.MySql97,
                IntegrationTestEnvironment.GetServerVersion(IntegrationDatabaseTarget.MySql97),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies driver cancellation and its diagnostic against MariaDB 10.11.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public async Task MariaDb1011_cancellation_token_honors_driver_cancellation_and_logs_cancellation_path()
    {
        await VerifyCancellationAsync(
                IntegrationDatabaseTarget.MariaDb1011,
                IntegrationTestEnvironment.GetServerVersion(IntegrationDatabaseTarget.MariaDb1011),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that MariaDB 11.4 honors driver cancellation and emits a
    /// cancellation diagnostic.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public async Task MariaDb114_cancellation_token_honors_driver_cancellation_and_logs_cancellation_path()
    {
        await VerifyCancellationAsync(
                IntegrationDatabaseTarget.MariaDb114,
                MySqlServerVersion.MariaDb(new Version(11, 4, 0)),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that MariaDB 11.8 honors driver cancellation and emits a cancellation diagnostic.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public async Task MariaDb118_cancellation_token_honors_driver_cancellation_and_logs_cancellation_path()
    {
        await VerifyCancellationAsync(
                IntegrationDatabaseTarget.MariaDb118,
                MySqlServerVersion.MariaDb(new Version(11, 8, 0)),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies driver cancellation and its diagnostic against MariaDB 12.3.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public async Task MariaDb123_cancellation_token_honors_driver_cancellation_and_logs_cancellation_path()
    {
        await VerifyCancellationAsync(
                IntegrationDatabaseTarget.MariaDb123,
                IntegrationTestEnvironment.GetServerVersion(IntegrationDatabaseTarget.MariaDb123),
                CancellationToken.None)
            .ConfigureAwait(false);
    }

    private static async Task VerifyCommandTimeoutAsync(
        IntegrationDatabaseTarget target,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);

        await using var context = new OperabilityContext(CreateOptions(connectionString, serverVersion, loggerFactory));
        context.Database.SetCommandTimeout(1);

        var query = context.Database.SqlQueryRaw<int>(LongRunningBenchmarkSql);

        // Act
        var caught = await Record
            .ExceptionAsync(() => query.SingleAsync(cancellationToken))
            .ConfigureAwait(false);

        var timeoutEntries = sink
            .Entries
            .Where(entry =>
                entry.EventId.Id == MySqlEventId.CommandTimeoutExhausted.Id
                && entry.Category == MySqlLoggerCategory.Resilience)
            .ToList();

        var resilienceEntries = sink
            .Entries
            .Where(entry => entry.Category == MySqlLoggerCategory.Resilience)
            .Select(entry => $"{entry.EventId.Id}:{entry.Message}")
            .ToList();

        // Assert
        var exception = Assert.IsType<MySqlException>(caught);

        Assert.Equal(MySqlErrorCode.CommandTimeoutExpired, exception.ErrorCode);
        Assert.True(
            timeoutEntries.Count == 1,
            $"Expected exactly one timeout exhaustion entry, but saw {timeoutEntries.Count}. Resilience entries: {string.Join(" | ", resilienceEntries)}");

        Assert.DoesNotContain(sink.Entries, entry => entry.EventId.Id == MySqlEventId.RetryAttempt.Id);
    }

    private static async Task VerifyCancellationAsync(
        IntegrationDatabaseTarget target,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        var connectionStringBuilder = new MySqlConnectionStringBuilder(
            IntegrationTestEnvironment.GetConnectionString(target))
        {
            CancellationTimeout = 1,
        };

        await using var context = new OperabilityContext(
            CreateOptions(connectionStringBuilder.ConnectionString, serverVersion, loggerFactory));

        // WHY: Keep the test's timed cancellation while also honoring cancellation of the enclosing operation.
        using var cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cancellationTokenSource.CancelAfter(TimeSpan.FromMilliseconds(200));

        var query = context.Database.SqlQueryRaw<int>(LongRunningBenchmarkSql);

        // Act
        var exception = await Record

            // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
            // ReSharper disable once AccessToDisposedClosure
            .ExceptionAsync(() => query.SingleAsync(cancellationTokenSource.Token))
            .ConfigureAwait(false);

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(exception);
        Assert.Contains(
            sink.Entries,
            entry => (entry.EventId.Id == MySqlEventId.SoftCancellation.Id
                    || entry.EventId.Id == MySqlEventId.HardCancellation.Id)
                && entry.Category == MySqlLoggerCategory.Resilience);
    }

    private static DbContextOptions<OperabilityContext> CreateOptions(
        string connectionString,
        MySqlServerVersion serverVersion,
        ILoggerFactory loggerFactory
    )
    {
        var builder = IntegrationTestDbContextOptions.Create<OperabilityContext>();

        builder.UseLoggerFactory(loggerFactory);
        builder.UseMySql(
            connectionString,
            serverVersion,
            options => options.EnableRetryOnFailure(maxRetryCount: 2, maxRetryDelay: TimeSpan.FromMilliseconds(1)));

        return builder.Options;
    }

    private sealed class OperabilityContext : DbContext
    {
        public OperabilityContext(
            DbContextOptions<OperabilityContext> options
        ) : base(options) { }
    }
}
