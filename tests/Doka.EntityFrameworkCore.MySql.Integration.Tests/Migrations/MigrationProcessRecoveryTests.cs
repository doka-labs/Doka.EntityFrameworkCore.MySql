namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies that an operating-system-level migrator failure cannot strand the
/// provider migration lock or prevent a later deployment from converging.
/// </summary>
[IntegrationDatabaseTest]
public sealed class MigrationProcessRecoveryTests
{
    private const string ConnectionStringEnvironmentVariable = "DOKA_MIGRATION_CONNECTION_STRING";
    private const string ServerVersionEnvironmentVariable = "DOKA_MIGRATION_SERVER_VERSION";
    private const string PauseFileEnvironmentVariable = "DOKA_MIGRATION_PAUSE_FILE";

    /// <summary>
    /// Verifies process-abort recovery against MySQL 8.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Killed_migrator_releases_lock_and_next_process_recovers_on_mysql84() => VerifyProcessRecoveryAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    /// <summary>
    /// Verifies process-abort recovery against MySQL 9.7.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Killed_migrator_releases_lock_and_next_process_recovers_on_mysql97() => VerifyProcessRecoveryAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    /// <summary>
    /// Verifies process-abort recovery against MariaDB 10.11.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Killed_migrator_releases_lock_and_next_process_recovers_on_mariadb1011() => VerifyProcessRecoveryAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    /// <summary>
    /// Verifies process-abort recovery against MariaDB 11.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Killed_migrator_releases_lock_and_next_process_recovers_on_mariadb114() => VerifyProcessRecoveryAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    /// <summary>
    /// Verifies process-abort recovery against MariaDB 11.8.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Killed_migrator_releases_lock_and_next_process_recovers_on_mariadb118() => VerifyProcessRecoveryAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    /// <summary>
    /// Verifies process-abort recovery against MariaDB 12.3.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Killed_migrator_releases_lock_and_next_process_recovers_on_mariadb123() => VerifyProcessRecoveryAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    /// <summary>
    /// Verifies process recovery for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="target">The database target used by the test.</param>
    private static async Task VerifyProcessRecoveryAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var baseConnectionString = IntegrationTestEnvironment.GetConnectionString(target);
        var databaseName = $"doka_migration_abort_{Guid.NewGuid():N}"[..45];
        var connectionString = IntegrationDatabaseUtilities.BuildConnectionString(baseConnectionString, databaseName);
        var serverVersion = IntegrationTestEnvironment.CreateRequest(target)
            .ServerVersionToken;

        var pauseFile = Path.Combine(Path.GetTempPath(), $"doka-migration-pause-{Guid.NewGuid():N}");
        var lockName = MySqlAdvisoryLockNaming.BuildLockName(connectionString);

        await IntegrationDatabaseUtilities
            .EnsureDatabaseExistsAsync(connectionString, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            // WHY: Recovery and repeat application must consume the state left by the killed migrator process.
            // Act
            await InterruptMigratorAsync(connectionString, serverVersion, pauseFile, lockName, cancellationToken)
                .ConfigureAwait(false);

            await AssertLockBecomesFreeAsync(connectionString, lockName, cancellationToken)
                .ConfigureAwait(false);

            await RunMigratorAsync(connectionString, serverVersion, "migrate", cancellationToken)
                .ConfigureAwait(false);

            await RunMigratorAsync(connectionString, serverVersion, "migrate", cancellationToken)
                .ConfigureAwait(false);

            await RunMigratorAsync(connectionString, serverVersion, "verify-latest", cancellationToken)
                .ConfigureAwait(false);

            // Assert
            await AssertMigratedStateAsync(connectionString, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            File.Delete(pauseFile);

            await IntegrationDatabaseUtilities
                .DropDatabaseAsync(connectionString)
                .ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Interrupts migrator for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connectionString">The target database connection string.</param>
    /// <param name="serverVersion">The configured database server version.</param>
    /// <param name="pauseFile">The pause file.</param>
    /// <param name="lockName">The lock name.</param>
    private static async Task InterruptMigratorAsync(
        string connectionString,
        string serverVersion,
        string pauseFile,
        string lockName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var process = StartMigrator(connectionString, serverVersion, "migrate", pauseFile);

        // WHY: Redirected pipes must drain while termination reaps the child,
        // including when the caller cancels the fault-injection scenario.
        var standardOutput = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var standardError = process.StandardError.ReadToEndAsync(CancellationToken.None);

        try
        {
            var pauseObserved = await WaitForPauseMarkerAsync(process, pauseFile, cancellationToken)
                .ConfigureAwait(false);

            if (!pauseObserved)
            {
                await TerminateProcessAsync(process, cancellationToken)
                    .ConfigureAwait(false);

                throw new InvalidOperationException(
                    "The migrator did not reach the process-abort checkpoint."
                    + Environment.NewLine
                    + $"stdout: {await standardOutput.ConfigureAwait(false)}"
                    + Environment.NewLine
                    + $"stderr: {await standardError.ConfigureAwait(false)}");
            }

            await VerifyLockIsHeldAsync(connectionString, lockName, cancellationToken)
                .ConfigureAwait(false);

            await TerminateProcessAsync(process, cancellationToken)
                .ConfigureAwait(false);

            Assert.NotEqual(0, process.ExitCode);
        }
        finally
        {
            if (!process.HasExited)
            {
                await TerminateProcessAsync(process, CancellationToken.None)
                    .ConfigureAwait(false);
            }

            _ = await standardOutput.ConfigureAwait(false);
            _ = await standardError.ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Runs migrator for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connectionString">The target database connection string.</param>
    /// <param name="serverVersion">The configured database server version.</param>
    /// <param name="command">The command.</param>
    private static async Task RunMigratorAsync(
        string connectionString,
        string serverVersion,
        string command,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var process = StartMigrator(connectionString, serverVersion, command, pauseFile: null);

        // WHY: Cancellation stops the command, but output draining belongs to
        // process cleanup and must not leave a child blocked on a full pipe.
        var standardOutput = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var standardError = process.StandardError.ReadToEndAsync(CancellationToken.None);
        var exited = process.WaitForExitAsync(CancellationToken.None);
        var output = string.Empty;
        var error = string.Empty;

        try
        {
            try
            {
                // WHY: Keep timeout and caller cancellation distinct while the
                // owned process and its exit task are always completed in finally.
                await exited
                    .WaitAsync(TimeSpan.FromSeconds(30), cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                // WHY: Cancellation must not detach a live migrator that still
                // owns a database lock or the redirected output streams.
                await TerminateProcessAsync(process, CancellationToken.None)
                    .ConfigureAwait(false);

                await exited.ConfigureAwait(false);
                output = await standardOutput.ConfigureAwait(false);
                error = await standardError.ConfigureAwait(false);
            }
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException(
                $"Migration workflow command '{command}' did not exit within 30 seconds."
                + Environment.NewLine
                + $"stdout: {output}"
                + Environment.NewLine
                + $"stderr: {error}",
                exception);
        }

        Assert.True(
            process.ExitCode == 0,
            $"Migration workflow command '{command}' exited with {process.ExitCode}."
            + Environment.NewLine
            + $"stdout: {output}"
            + Environment.NewLine
            + $"stderr: {error}");
    }

    private static Process StartMigrator(
        string connectionString,
        string serverVersion,
        string command,
        string? pauseFile
    )
    {
        var repositoryRoot = FindRepositoryRoot();
        var executablePath = Path.Combine(
            repositoryRoot,
            "artifacts",
            "bin",
            "MigrationsWorkflow",
#if DEBUG
            "debug",
#else
            "release",
#endif
            "MigrationsWorkflow.dll");

        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException(
                "The migration workflow executable was not built with the integration tests.",
                executablePath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        startInfo.ArgumentList.Add(executablePath);
        startInfo.ArgumentList.Add(command);
        startInfo.Environment[ConnectionStringEnvironmentVariable] = connectionString;
        startInfo.Environment[ServerVersionEnvironmentVariable] = serverVersion;

        if (pauseFile is null)
        {
            startInfo.Environment.Remove(PauseFileEnvironmentVariable);
        }
        else
        {
            startInfo.Environment[PauseFileEnvironmentVariable] = pauseFile;
        }

        return Process.Start(startInfo)
            ?? throw new InvalidOperationException("The migration workflow process could not be started.");
    }

    /// <summary>
    /// Waits for pause marker for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="process">The process.</param>
    /// <param name="pauseFile">The pause file.</param>
    private static async Task<bool> WaitForPauseMarkerAsync(
        Process process,
        string pauseFile,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeout = Stopwatch.StartNew();

        while (timeout.Elapsed < TimeSpan.FromSeconds(15))
        {
            if (File.Exists(pauseFile))
            {
                return true;
            }

            if (process.HasExited)
            {
                return false;
            }

            await Task
                .Delay(TimeSpan.FromMilliseconds(50), cancellationToken)
                .ConfigureAwait(false);
        }

        return File.Exists(pauseFile);
    }

    /// <summary>
    /// Terminates the migrator and waits until its operating-system process exits.
    /// </summary>
    /// <param name="process">The started migrator process.</param>
    /// <param name="cancellationToken">The token checked before termination begins.</param>
    private static async Task TerminateProcessAsync(
        Process process,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // WHY: Once termination begins it must finish even if the caller cancels;
        // leaving a live child would leak its migration lock into later tests.
        if (!process.HasExited)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
                // The child can exit between the status check and Kill.
            }
        }

        await process
            .WaitForExitAsync(CancellationToken.None)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies lock is held for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connectionString">The target database connection string.</param>
    /// <param name="lockName">The lock name.</param>
    private static async Task VerifyLockIsHeldAsync(
        string connectionString,
        string lockName,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT IS_USED_LOCK(@name);";
        command.Parameters.AddWithValue("@name", lockName);

        // Act
        var lockOwner = await command
            .ExecuteScalarAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.NotNull(lockOwner);
    }

    /// <summary>
    /// Verifies lock becomes free for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connectionString">The target database connection string.</param>
    /// <param name="lockName">The lock name.</param>
    private static async Task AssertLockBecomesFreeAsync(
        string connectionString,
        string lockName,
        CancellationToken cancellationToken
    )
    {
        var timeout = Stopwatch.StartNew();

        while (timeout.Elapsed < TimeSpan.FromSeconds(10))
        {
            await using var connection = new MySqlConnection(connectionString);
            await connection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT IS_FREE_LOCK(@name);";
            command.Parameters.AddWithValue("@name", lockName);

            var result = await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false);

            if (Convert.ToInt64(result, CultureInfo.InvariantCulture) == 1L)
            {
                return;
            }

            await Task
                .Delay(TimeSpan.FromMilliseconds(50), cancellationToken)
                .ConfigureAwait(false);
        }

        throw new TimeoutException(
            "The database server did not release the migration lock after the migrator process terminated.");
    }

    /// <summary>
    /// Verifies migrated state for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connectionString">The target database connection string.</param>
    private static async Task AssertMigratedStateAsync(
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using (var historyCommand = connection.CreateCommand())
        {
            historyCommand.CommandText = "SELECT COUNT(*) FROM `__EFMigrationsHistory`;";

            Assert.Equal(
                3L,
                Convert.ToInt64(
                    await historyCommand
                        .ExecuteScalarAsync(cancellationToken)
                        .ConfigureAwait(false),
                    CultureInfo.InvariantCulture));
        }

        await using (var dataCommand = connection.CreateCommand())
        {
            dataCommand.CommandText = "SELECT COUNT(*) FROM `MigrationWorkflowItems` "
                + "WHERE (`Id` IN (1, 2) "
                + "AND `EffectiveDate` = DATE '2026-08-17' "
                + "AND `EffectiveTime` = TIME '12:34:56.123456') "
                + "OR (`Id` = 3 "
                + "AND `EffectiveDate` = DATE '2028-02-03' "
                + "AND `EffectiveTime` = TIME '04:05:06.654321');";

            Assert.Equal(
                3L,
                Convert.ToInt64(
                    await dataCommand
                        .ExecuteScalarAsync(cancellationToken)
                        .ConfigureAwait(false),
                    CultureInfo.InvariantCulture));
        }
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Doka.EntityFrameworkCore.MySql.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            "Could not locate the repository root from the integration-test output path.");
    }
}
