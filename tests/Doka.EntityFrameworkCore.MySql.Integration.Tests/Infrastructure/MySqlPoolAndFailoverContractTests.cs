using System.Net;
using System.Net.Sockets;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies bounded pool behavior, session cleanup, broken-connection eviction,
/// and ordered multi-host failover through the provider's connection path.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "FailureConfigurationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed class MySqlPoolAndFailoverContractTests
{
    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies a saturated pool rejects further work and recovers once a connection returns.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Saturated_pool_times_out_and_recovers_after_a_connection_returns(
        string targetName
    ) => VerifyPoolSaturationAndRecoveryAsync(
        GetConnectionString(targetName),
        GetServerVersion(targetName),
        CancellationToken.None);

    /// <summary>Verifies a caller waiting for a pooled connection can cancel the wait.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Pool_wait_can_be_cancelled(
        string targetName
    ) => VerifyPoolWaitCanBeCancelledAsync(GetConnectionString(targetName), CancellationToken.None);

    /// <summary>Verifies session state does not leak to the next user of a pooled connection.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Pooled_connection_resets_session_state_before_reuse(
        string targetName
    ) => VerifySessionResetAsync(GetConnectionString(targetName), CancellationToken.None);

    /// <summary>Verifies a connection killed by the server is not handed out again.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Broken_connection_is_evicted_from_the_pool(
        string targetName
    ) => VerifyBrokenConnectionIsEvictedAsync(GetConnectionString(targetName), CancellationToken.None);

    /// <summary>Verifies an unreachable first host fails over to the next configured host.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Unreachable_first_host_fails_over_to_the_next_host(
        string targetName
    ) => VerifyMultiHostFailoverAsync(
        GetConnectionString(targetName),
        GetServerVersion(targetName),
        CancellationToken.None);

    private static string GetConnectionString(
        string targetName
    ) => IntegrationTestEnvironment.GetConnectionString(Enum.Parse<IntegrationDatabaseTarget>(targetName));

    private static MySqlServerVersion GetServerVersion(
        string targetName
    ) => IntegrationTestEnvironment.GetServerVersion(Enum.Parse<IntegrationDatabaseTarget>(targetName));

    private static async Task VerifyPoolSaturationAndRecoveryAsync(
        string baseConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = CreateIsolatedPoolConnectionString(
            baseConnectionString,
            maximumPoolSize: 2,
            connectionTimeout: 1);

        await using var firstConnection = new MySqlConnection(connectionString);
        await MySqlConnection
            .ClearPoolAsync(firstConnection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await using var secondConnection = new MySqlConnection(connectionString);
            await firstConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            await secondConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            // Act
            // WHY: Saturation, lease release and recovery must share one pool
            // to prove that a timeout does not prevent the next lease.
            Exception? timeoutFailure;

            await using (var timedOutConnection = new MySqlConnection(connectionString))
            {
                timeoutFailure = await Record
                    .ExceptionAsync(timedOutConnection.OpenAsync)
                    .ConfigureAwait(false);
            }

            var releasedServerThread = firstConnection.ServerThread;
            await firstConnection
                .CloseAsync()
                .ConfigureAwait(false);

            await using var recoveredConnection = new MySqlConnection(connectionString);
            await recoveredConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            await using var context = new PoolContractContext(
                IntegrationTestDbContextOptions
                    .Create<PoolContractContext>()
                    .UseMySql(recoveredConnection, serverVersion)
                    .Options);

            var scalar = await context
                .Database
                .SqlQueryRaw<int>("SELECT 1 AS Value")
                .SingleAsync(cancellationToken)
                .ConfigureAwait(false);

            // Assert
            Assert.IsType<MySqlException>(timeoutFailure);
            Assert.Equal(releasedServerThread, recoveredConnection.ServerThread);
            Assert.Equal(1, scalar);
        }
        finally
        {
            await MySqlConnection
                .ClearPoolAsync(firstConnection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyPoolWaitCanBeCancelledAsync(
        string baseConnectionString,
        CancellationToken cancellationToken
    )
    {
        // Keep the connection timeout well outside the cancellation path. A
        // timer race between both outcomes made scheduler load decide which
        // exception the contract observed.

        // Arrange
        var connectionString = CreateIsolatedPoolConnectionString(
            baseConnectionString,
            maximumPoolSize: 1,
            connectionTimeout: 30);

        await using var blockingConnection = new MySqlConnection(connectionString);
        await MySqlConnection
            .ClearPoolAsync(blockingConnection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await blockingConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            await using var cancelledConnection = new MySqlConnection(connectionString);
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            // Act
            var pendingOpen = cancelledConnection.OpenAsync(cancellation.Token);

            var completedBeforeCancellation = pendingOpen.IsCompleted;

            await cancellation
                .CancelAsync()
                .ConfigureAwait(false);

            var exception = await Record
                .ExceptionAsync(() => pendingOpen)
                .ConfigureAwait(false);

            // Assert
            Assert.False(completedBeforeCancellation);
            Assert.IsAssignableFrom<OperationCanceledException>(exception);
        }
        finally
        {
            await MySqlConnection
                .ClearPoolAsync(blockingConnection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifySessionResetAsync(
        string baseConnectionString,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = CreateIsolatedPoolConnectionString(
            baseConnectionString,
            maximumPoolSize: 1,
            connectionTimeout: 2);

        await using var initialConnection = new MySqlConnection(connectionString);
        await MySqlConnection
            .ClearPoolAsync(initialConnection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await initialConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            var initialServerThread = initialConnection.ServerThread;

            // Act
            var initialSqlMode = await ReadSessionSqlModeAsync(initialConnection, cancellationToken)
                .ConfigureAwait(false);

            await using (var command = initialConnection.CreateCommand())
            {
                // User variables, SQL mode, and temporary tables exercise three
                // independent categories of state that must not leak between
                // logical users of the same physical pooled connection.
                command.CommandText = "SET @doka_session_marker = 41;"
                    + "SET SESSION sql_mode = 'ANSI_QUOTES,NO_BACKSLASH_ESCAPES';"
                    + "CREATE TEMPORARY TABLE `DokaPoolResetMarker` (`Id` int NOT NULL);";

                _ = await command
                    .ExecuteNonQueryAsync(cancellationToken)
                    .ConfigureAwait(false);
            }

            await initialConnection
                .CloseAsync()
                .ConfigureAwait(false);

            await using var reusedConnection = new MySqlConnection(connectionString);
            await reusedConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            await using var markerCommand = reusedConnection.CreateCommand();
            markerCommand.CommandText = "SELECT @doka_session_marker;";

            var marker = await markerCommand
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false);

            var restoredSqlMode = await ReadSessionSqlModeAsync(reusedConnection, cancellationToken)
                .ConfigureAwait(false);

            var missingTable = await Record
                .ExceptionAsync(() => ExecuteScalarAsync(

                    // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
                    // ReSharper disable once AccessToDisposedClosure
                    reusedConnection,
                    "SELECT COUNT(*) FROM `DokaPoolResetMarker`;",
                    cancellationToken))
                .ConfigureAwait(false);

            // Assert
            Assert.Equal(initialServerThread, reusedConnection.ServerThread);
            Assert.Equal(DBNull.Value, marker);
            Assert.Equal(initialSqlMode, restoredSqlMode);
            Assert.IsType<MySqlException>(missingTable);
        }
        finally
        {
            await MySqlConnection
                .ClearPoolAsync(initialConnection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyBrokenConnectionIsEvictedAsync(
        string directConnectionString,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var directBuilder = new MySqlConnectionStringBuilder(directConnectionString);
        await using var proxy = new TcpFaultProxy(directBuilder.Server, checked((int)directBuilder.Port));
        var proxiedBuilder = new MySqlConnectionStringBuilder(proxy.BuildConnectionString(directConnectionString))
        {
            Pooling = true,
            ConnectionReset = true,
            MaximumPoolSize = 1,
            ConnectionTimeout = 2,
            ApplicationName = $"doka-broken-pool-{Guid.NewGuid():N}",
        };

        await using var faultedConnection = new MySqlConnection(proxiedBuilder.ConnectionString);
        await MySqlConnection
            .ClearPoolAsync(faultedConnection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await faultedConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            // Act
            var faultedServerThread = faultedConnection.ServerThread;

            var droppedConnectionCount = proxy.DropActiveConnections();
            var fault = await Record

                // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
                // ReSharper disable once AccessToDisposedClosure
                .ExceptionAsync(() => ExecuteScalarAsync(faultedConnection, "SELECT 1", cancellationToken))
                .ConfigureAwait(false);

            await faultedConnection
                .CloseAsync()
                .ConfigureAwait(false);

            await using var replacementConnection = new MySqlConnection(proxiedBuilder.ConnectionString);
            await replacementConnection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            var scalar = Convert.ToInt64(
                await ExecuteScalarAsync(replacementConnection, "SELECT 1", cancellationToken)
                    .ConfigureAwait(false),
                CultureInfo.InvariantCulture);

            // Assert
            Assert.True(droppedConnectionCount > 0);
            Assert.True(
                fault is MySqlException or SocketException,

                // WHY: The message describes the failing case, where the value can be null.
                // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
                $"Expected a provider or socket failure, but observed {fault?.GetType().FullName ?? "no failure"}.");

            Assert.NotEqual(faultedServerThread, replacementConnection.ServerThread);
            Assert.Equal(1L, scalar);
        }
        finally
        {
            await MySqlConnection
                .ClearPoolAsync(faultedConnection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyMultiHostFailoverAsync(
        string directConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var directBuilder = new MySqlConnectionStringBuilder(directConnectionString);
        var healthyHost = IPAddress.IPv6Loopback;
        await using var proxy = new TcpFaultProxy(
            directBuilder.Server,
            checked((int)directBuilder.Port),
            healthyHost);

        var unavailableHost = IPAddress.Parse(TcpFaultProxy.UnavailableTcpHost);

        using (var unavailableClient = new TcpClient(AddressFamily.InterNetwork))
        {
            // WHY: TCP rejects this broadcast destination before connecting.
            // Unlike an unused loopback port, another parallel listener cannot
            // make the first host available. Both hosts remain numeric literals.
            _ = await Assert
                .ThrowsAsync<SocketException>(() => unavailableClient
                    .ConnectAsync(
                        unavailableHost,
                        proxy.Port,
                        cancellationToken)
                    .AsTask())
                .ConfigureAwait(false);
        }

        var failoverConnectionString = new MySqlConnectionStringBuilder(directConnectionString)
        {
            Server = $"{unavailableHost},{proxy.Host}",
            Port = (uint)proxy.Port,
            LoadBalance = MySqlLoadBalance.FailOver,
            Pooling = false,
            ConnectionTimeout = 2,
            SslMode = MySqlSslMode.Disabled,
        }.ConnectionString;

        // Act
        await using var context = new PoolContractContext(
            IntegrationTestDbContextOptions
                .Create<PoolContractContext>()
                .UseMySql(failoverConnectionString, serverVersion)
                .Options);

        var scalar = await context
            .Database
            .SqlQueryRaw<int>("SELECT 1 AS Value")
            .SingleAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(1, scalar);
        Assert.Contains(proxy.GetObservedQueries(), query => query.Contains("SELECT 1", StringComparison.Ordinal));
    }

    private static string CreateIsolatedPoolConnectionString(
        string baseConnectionString,
        uint maximumPoolSize,
        uint connectionTimeout
    )
    {
        return new MySqlConnectionStringBuilder(baseConnectionString)
        {
            Pooling = true,
            ConnectionReset = true,
            AllowUserVariables = true,
            MinimumPoolSize = 0,
            MaximumPoolSize = maximumPoolSize,
            ConnectionTimeout = connectionTimeout,
            ApplicationName = $"doka-pool-contract-{Guid.NewGuid():N}",
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
        }.ConnectionString;
    }

    private static async Task<object?> ExecuteScalarAsync(
        MySqlConnection connection,
        string commandText,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        return await command
            .ExecuteScalarAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<string> ReadSessionSqlModeAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        return Assert.IsType<string>(
            await ExecuteScalarAsync(connection, "SELECT @@SESSION.sql_mode;", cancellationToken)
                .ConfigureAwait(false));
    }

    private sealed class PoolContractContext : DbContext
    {
        public PoolContractContext(
            DbContextOptions<PoolContractContext> options
        ) : base(options) { }
    }
}
