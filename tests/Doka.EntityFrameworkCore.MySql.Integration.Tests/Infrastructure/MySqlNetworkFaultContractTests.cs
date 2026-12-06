namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Injects deterministic TCP failures at the query and transaction protocol
/// boundaries, then proves provider recovery, commit reconciliation, and
/// duplicate-effect protection against representative supported engines.
/// </summary>
[IntegrationDatabaseTest]
[Collection(ProcessWideIntegrationTestGroup.Name)]
[Trait("Category", "DriverContract")]
[Trait("Category", "FaultContract")]
public sealed class MySqlNetworkFaultContractTests
{
    private const string TableName = "DokaNetworkFaultContract";

    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies a connection dropped before a query fails that query only.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Disconnect_before_query_fails_the_query_and_leaves_the_server_reachable(
        string targetName
    ) => WithFaultTableAsync(targetName, VerifyDisconnectBeforeQueryAsync, CancellationToken.None);

    /// <summary>Verifies a connection dropped while rows stream fails the read only.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Disconnect_during_read_fails_the_read_and_leaves_the_server_reachable(
        string targetName
    ) => WithFaultTableAsync(targetName, VerifyDisconnectDuringReadAsync, CancellationToken.None);

    /// <summary>Verifies a lost COMMIT request fails the commit without a stored effect.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Lost_commit_request_fails_the_commit_without_an_effect(
        string targetName
    ) => WithFaultTableAsync(targetName, VerifyCommitRequestLossAsync, CancellationToken.None);

    /// <summary>Verifies a lost COMMIT response is reported as unknown and replays at most once.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Disconnect_before_commit_response_reports_an_unknown_commit_and_replays_at_most_once(
        string targetName
    ) => WithFaultTableAsync(targetName, VerifyDisconnectBeforeCommitResponseAsync, CancellationToken.None);

    /// <summary>Verifies a connection dropped after the COMMIT response keeps the committed effect.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Disconnect_after_commit_response_keeps_the_committed_effect(
        string targetName
    ) => WithFaultTableAsync(targetName, VerifyDisconnectAfterCommitResponseAsync, CancellationToken.None);

    private static async Task WithFaultTableAsync(
        string targetName,
        Func<string, MySqlServerVersion, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
        var directConnectionString = IntegrationTestEnvironment.GetConnectionString(target);

        await ResetTableAsync(directConnectionString, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await scenario(
                    directConnectionString,
                    IntegrationTestEnvironment.GetServerVersion(target),
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await ResetTableAsync(directConnectionString, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyDisconnectBeforeQueryAsync(
        string directConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var proxy = CreateProxy(directConnectionString);

        await using var context = CreateContext(proxy.BuildConnectionString(directConnectionString), serverVersion);

        await context
            .Database
            .OpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        // Act
        var droppedConnectionCount = proxy.DropActiveConnections();
        var exception = await Record

            // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
            // ReSharper disable once AccessToDisposedClosure
            .ExceptionAsync(() => context
                .Database
                .SqlQueryRaw<int>("SELECT 1 AS Value")
                .SingleAsync(cancellationToken))
            .ConfigureAwait(false);

        var directResult = await ExecuteScalarAsync(directConnectionString, "SELECT 1", cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(droppedConnectionCount > 0);
        Assert.NotNull(exception);
        Assert.Equal(1, directResult);
    }

    private static async Task VerifyDisconnectDuringReadAsync(
        string directConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var proxy = CreateProxy(directConnectionString);
        await using var context = CreateContext(proxy.BuildConnectionString(directConnectionString), serverVersion);

        await context
            .Database
            .OpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = context
            .Database
            .GetDbConnection()
            .CreateCommand();

        command.CommandText = """
        /* doka_stream_fault */
        WITH RECURSIVE sequence AS (
            SELECT 1 AS value
            UNION ALL
            SELECT value + 1 FROM sequence WHERE value < 50
        )
        SELECT value, value * 2 FROM sequence
        """;

        command.CommandTimeout = 10;
        proxy.ArmQueryResponseFault("doka_stream_fault", responsePacketsToForward: 5);

        // Act
        var exception = await Record
            .ExceptionAsync(async () =>
            {
                // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
                // ReSharper disable once AccessToDisposedClosure
                await using var reader = await command
                    .ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken)
                    .ConfigureAwait(false);

                while (await reader
                    .ReadAsync(cancellationToken)
                    .ConfigureAwait(false)) { }
            })
            .ConfigureAwait(false);

        await proxy
            .WaitForQueryResponseFaultAsync(TimeSpan.FromSeconds(10), cancellationToken)
            .ConfigureAwait(false);

        var directResult = await ExecuteScalarAsync(directConnectionString, "SELECT 1", cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.NotNull(exception);
        Assert.Equal(1, directResult);
    }

    private static async Task VerifyCommitRequestLossAsync(
        string directConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var operationId = $"before-request-{Guid.NewGuid():N}";
        await using var proxy = CreateProxy(directConnectionString);
        await using var context = CreateContext(proxy.BuildConnectionString(directConnectionString), serverVersion);

        await context
            .Database
            .OpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var transaction = await context
            .Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await InsertOperationAsync(context, operationId, cancellationToken)
            .ConfigureAwait(false);

        proxy.ArmCommitFault(CommitFaultMode.BeforeRequest);

        // Act
        var exception = await Record

            // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
            // ReSharper disable once AccessToDisposedClosure
            .ExceptionAsync(() => transaction.CommitAsync(cancellationToken))
            .ConfigureAwait(false);

        var faultMode = await proxy
            .WaitForCommitFaultAsync(TimeSpan.FromSeconds(10), cancellationToken)
            .ConfigureAwait(false);

        var operationCount = await CountOperationAsync(directConnectionString, operationId, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(
            exception is not null,
            $"COMMIT request loss did not fail. Observed queries: {string.Join(" | ", proxy.GetObservedQueries())}");

        Assert.Equal(CommitFaultMode.BeforeRequest, faultMode);
        Assert.Equal(0, operationCount);
    }

    private static async Task VerifyDisconnectBeforeCommitResponseAsync(
        string directConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var operationId = $"before-response-{Guid.NewGuid():N}";
        await using var proxy = CreateProxy(directConnectionString);
        using var telemetry = new CommitUnknownTelemetrySink();
        var logSink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(logSink)));
        using var rootActivity = new Activity("doka-commit-unknown-contract").Start();
        await using var context = CreateContext(
            proxy.BuildConnectionString(directConnectionString),
            serverVersion,
            loggerFactory);

        await context
            .Database
            .OpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var transaction = await context
            .Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await InsertOperationAsync(context, operationId, cancellationToken)
            .ConfigureAwait(false);

        proxy.ArmCommitFault(CommitFaultMode.BeforeResponse);

        // Act
        // WHY: Commit ambiguity and duplicate replay must refer to the same
        // operation ID, otherwise the at-most-once effect is not observed.
        var commitException = await Record

            // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
            // ReSharper disable once AccessToDisposedClosure
            .ExceptionAsync(() => transaction.CommitAsync(cancellationToken))
            .ConfigureAwait(false);

        var faultMode = await proxy
            .WaitForCommitFaultAsync(TimeSpan.FromSeconds(10), cancellationToken)
            .ConfigureAwait(false);

        var operationCountBeforeReplay = await CountOperationAsync(
                directConnectionString,
                operationId,
                cancellationToken)
            .ConfigureAwait(false);

        var duplicateFailure = await Record
            .ExceptionAsync(() => InsertOperationDirectAsync(directConnectionString, operationId, cancellationToken))
            .ConfigureAwait(false);

        var operationCountAfterReplay = await CountOperationAsync(
                directConnectionString,
                operationId,
                cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.NotNull(commitException);
        Assert.Equal(CommitFaultMode.BeforeResponse, faultMode);

        var logEntry = Assert.Single(logSink.Entries, entry => entry.EventId == MySqlEventId.CommitUnknown);
        var activity = Assert.Single(
            telemetry.Activities,
            candidate => candidate.OperationName == MySqlDiagnostics.CommitUnknownSpanName);

        Assert.Equal(rootActivity.TraceId, activity.TraceId);
        Assert.Equal(activity.TraceId.ToString(), logEntry.TraceId);
        Assert.Equal(activity.SpanId.ToString(), logEntry.SpanId);
        Assert.True(telemetry.CommitUnknownMeasurements > 0);
        Assert.All(
            telemetry.CommitUnknownTagSets,
            tags => Assert.Equal(
                serverVersion.IsMariaDb
                    ? MySqlDiagnosticTags.MariaDb
                    : MySqlDiagnosticTags.MySql,
                tags[MySqlDiagnosticTags.Engine]));

        Assert.Equal(1, operationCountBeforeReplay);

        var duplicateException = Assert.IsType<MySqlException>(duplicateFailure);

        Assert.Equal(MySqlErrorCode.DuplicateKeyEntry, duplicateException.ErrorCode);
        Assert.Equal(1, operationCountAfterReplay);
    }

    private static async Task VerifyDisconnectAfterCommitResponseAsync(
        string directConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var operationId = $"after-response-{Guid.NewGuid():N}";
        await using var proxy = CreateProxy(directConnectionString);
        await using var context = CreateContext(proxy.BuildConnectionString(directConnectionString), serverVersion);

        await context
            .Database
            .OpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var transaction = await context
            .Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await InsertOperationAsync(context, operationId, cancellationToken)
            .ConfigureAwait(false);

        proxy.ArmCommitFault(CommitFaultMode.AfterResponse);

        // Act
        await transaction
            .CommitAsync(cancellationToken)
            .ConfigureAwait(false);

        var faultMode = await proxy
            .WaitForCommitFaultAsync(TimeSpan.FromSeconds(10), cancellationToken)
            .ConfigureAwait(false);

        var queryException = await Record

            // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
            // ReSharper disable once AccessToDisposedClosure
            .ExceptionAsync(() => context
                .Database
                .SqlQueryRaw<int>("SELECT 1 AS Value")
                .SingleAsync(cancellationToken))
            .ConfigureAwait(false);

        var operationCount = await CountOperationAsync(directConnectionString, operationId, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(CommitFaultMode.AfterResponse, faultMode);
        Assert.NotNull(queryException);
        Assert.Equal(1, operationCount);
    }

    private static FaultContractContext CreateContext(
        string connectionString,
        MySqlServerVersion serverVersion,
        ILoggerFactory? loggerFactory = null
    )
    {
        var options = IntegrationTestDbContextOptions.Create<FaultContractContext>();

        if (loggerFactory is not null)
        {
            options.UseLoggerFactory(loggerFactory);
        }

        options.UseMySql(connectionString, serverVersion);

        return new FaultContractContext(options.Options);
    }

    private static TcpFaultProxy CreateProxy(
        string connectionString
    )
    {
        var builder = new MySqlConnectionStringBuilder(connectionString);

        return new TcpFaultProxy(builder.Server, checked((int)builder.Port));
    }

    private static async Task InsertOperationAsync(
        DbContext context,
        string operationId,
        CancellationToken cancellationToken
    ) => _ = await context
        .Database
        .ExecuteSqlRawAsync(
            $"INSERT INTO {TableName} (OperationId, EffectCount) VALUES ({{0}}, 1)",
            new object[] { operationId },
            cancellationToken)
        .ConfigureAwait(false);

    private static async Task InsertOperationDirectAsync(
        string connectionString,
        string operationId,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = $"INSERT INTO {TableName} (OperationId, EffectCount) VALUES (@operationId, 1)";
        command.Parameters.AddWithValue("@operationId", operationId);
        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<int> CountOperationAsync(
        string connectionString,
        string operationId,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {TableName} WHERE OperationId = @operationId";
        command.Parameters.AddWithValue("@operationId", operationId);

        return Convert.ToInt32(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false),
            CultureInfo.InvariantCulture);
    }

    private static async Task<int> ExecuteScalarAsync(
        string connectionString,
        string sql,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = sql;

        return Convert.ToInt32(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false),
            CultureInfo.InvariantCulture);
    }

    private static async Task ResetTableAsync(
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            DROP TABLE IF EXISTS {TableName};
            CREATE TABLE {TableName} (
                OperationId varchar(64) NOT NULL PRIMARY KEY,
                EffectCount int NOT NULL
            );
            """;

        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private sealed class FaultContractContext : DbContext
    {
        public FaultContractContext(
            DbContextOptions<FaultContractContext> options
        ) : base(options) { }
    }

    private sealed class CommitUnknownTelemetrySink : IDisposable
    {
        private readonly ActivityListener _activityListener;
        private readonly ConcurrentQueue<IReadOnlyDictionary<string, object?>> _commitUnknownTagSets = new();
        private readonly MeterListener _meterListener = new();
        private long _commitUnknownMeasurements;

        public CommitUnknownTelemetrySink()
        {
            _activityListener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == MySqlDiagnostics.SourceName,
                Sample = SampleActivity,
                ActivityStopped = Activities.Enqueue,
            };

            ActivitySource.AddActivityListener(_activityListener);

            _meterListener.InstrumentPublished = (instrument,
                listener) =>
            {
                if (instrument.Meter.Name == MySqlDiagnostics.SourceName
                    && instrument.Name == MySqlDiagnostics.CommitUnknownTotalMetricName)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            };

            _meterListener.SetMeasurementEventCallback<long>((_,
                measurement,
                tags,
                _) =>
            {
                Interlocked.Add(ref _commitUnknownMeasurements, measurement);
                _commitUnknownTagSets.Enqueue(
                    tags
                        .ToArray()
                        .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));
            });

            _meterListener.Start();
        }

        public ConcurrentQueue<Activity> Activities { get; } = new();

        public long CommitUnknownMeasurements => Interlocked.Read(ref _commitUnknownMeasurements);

        public IReadOnlyCollection<IReadOnlyDictionary<string, object?>> CommitUnknownTagSets => _commitUnknownTagSets;

        public void Dispose()
        {
            _activityListener.Dispose();
            _meterListener.Dispose();
        }

        private static ActivitySamplingResult SampleActivity(
            ref ActivityCreationOptions<ActivityContext> _
        ) => ActivitySamplingResult.AllDataAndRecorded;
    }
}
