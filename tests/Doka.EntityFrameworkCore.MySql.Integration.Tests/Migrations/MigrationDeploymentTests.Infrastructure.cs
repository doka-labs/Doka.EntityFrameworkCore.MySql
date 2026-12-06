namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MigrationDeploymentTests
{
    /// <summary>Owns one database on a selected engine and runs the deployment tools against it.</summary>
    private sealed class Deployment : IAsyncDisposable
    {
        private readonly string _connectionString;
        private readonly TestDatabaseEndpoint _endpoint;
        private readonly string _serverVersion;

        private Deployment(
            IntegrationDatabaseTarget target,
            TestDatabaseEndpoint endpoint,
            string connectionString
        )
        {
            Target = target;
            _endpoint = endpoint;
            _connectionString = connectionString;
            _serverVersion = endpoint.ServerVersionToken;
        }

        /// <summary>Gets the engine this deployment runs on.</summary>
        public IntegrationDatabaseTarget Target { get; }

        /// <summary>Drops the database of this deployment.</summary>
        public async ValueTask DisposeAsync()
            => await IntegrationDatabaseUtilities.DropDatabaseAsync(_connectionString);

        /// <summary>Creates an empty database owned by one test case.</summary>
        /// <param name="targetName">The name of the engine.</param>
        /// <param name="cancellationToken">The token to observe while the database is created.</param>
        public static async Task<Deployment> CreateAsync(
            string targetName,
            CancellationToken cancellationToken
        )
        {
            var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
            var endpoint = IntegrationTestEnvironment.GetEndpoint(target);

            // WHY: dotnet ef passes the connection string on to the design-time context; without the password
            // kept in it the tools could not open their own connection.
            var builder = new MySqlConnectionStringBuilder(
                IntegrationDatabaseUtilities.BuildConnectionString(
                    endpoint.ConnectionString,
                    $"doka_deployment_{Guid.NewGuid():N}"))
            {
                PersistSecurityInfo = true,
            };

            await IntegrationDatabaseUtilities.EnsureDatabaseExistsAsync(builder.ConnectionString, cancellationToken);

            return new Deployment(target, endpoint, builder.ConnectionString);
        }

        /// <summary>Runs one command of the sample application and requires it to succeed.</summary>
        /// <param name="command">The command of the MigrationsWorkflow application.</param>
        /// <param name="cancellationToken">The token to observe while the application runs.</param>
        public async Task RunWorkflowAsync(
            string command,
            CancellationToken cancellationToken
        )
        {
            var executable = Path.Combine(
                MigrationDeploymentArtifacts.RepositoryRoot,
                "artifacts",
                "bin",
                "MigrationsWorkflow",
                MigrationDeploymentArtifacts.Configuration.ToLowerInvariant(),
                "MigrationsWorkflow.dll");

            var result = await TestProcess.RunAsync(
                Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
                [executable, command],
                MigrationDeploymentArtifacts.RepositoryRoot,
                ToolEnvironment(),
                standardInput: null,
                cancellationToken);

            Assert.True(result.ExitCode == 0, $"{command} failed on {Target}:{Environment.NewLine}{result.Output}");
        }

        /// <summary>Runs <c>dotnet ef database update</c> and requires it to succeed.</summary>
        /// <param name="migration">The target migration, or null for the latest.</param>
        /// <param name="cancellationToken">The token to observe while the tools run.</param>
        public async Task RunEfUpdateAsync(
            string? migration,
            CancellationToken cancellationToken
        )
        {
            string[] arguments = migration is null
                ? ["database", "update", "--connection", _connectionString]
                : ["database", "update", migration, "--connection", _connectionString];

            var result = await MigrationDeploymentArtifacts.RunEfAsync(
                arguments,
                _serverVersion,
                cancellationToken,
                ToolEnvironment());

            Assert.True(
                result.ExitCode == 0,
                $"database update failed on {Target}:{Environment.NewLine}{result.Output}");
        }

        /// <summary>Runs the migration bundle and requires it to succeed.</summary>
        /// <param name="bundle">The path of the bundle.</param>
        /// <param name="migration">The target migration, or null for the latest.</param>
        /// <param name="cancellationToken">The token to observe while the bundle runs.</param>
        public async Task RunBundleAsync(
            string bundle,
            string? migration,
            CancellationToken cancellationToken
        )
        {
            string[] arguments = migration is null
                ? ["--connection", _connectionString]
                : [migration, "--connection", _connectionString];

            var result = await TestProcess.RunAsync(
                bundle,
                arguments,
                MigrationDeploymentArtifacts.RepositoryRoot,
                ToolEnvironment(),
                standardInput: null,
                cancellationToken);

            Assert.True(result.ExitCode == 0, $"The bundle failed on {Target}:{Environment.NewLine}{result.Output}");
        }

        /// <summary>Feeds a script to the command-line client inside the server's container.</summary>
        /// <param name="script">The script, as a user pipes it into the client.</param>
        /// <param name="cancellationToken">The token to observe while the client runs.</param>
        public Task<TestProcessResult> RunClientAsync(
            string script,
            CancellationToken cancellationToken
        )
        {
            // WHY: A generated script uses the client's DELIMITER directive, so only the client itself shows
            // whether a user can run it. An endpoint supplied from outside has no container to run the client in.
            // WHY: xUnit 2 cannot skip a test while it runs, so an endpoint without a container fails here with
            // the reason instead of at the docker call.
            Assert.True(
                _endpoint.ContainerId is not null,
                "The script cases need a test-owned container for the server's client; do not supply the endpoint.");

            var builder = new MySqlConnectionStringBuilder(_connectionString);

            return TestProcess.RunAsync(
                "docker",
                [
                    "exec", "--interactive",
                    "--env", $"MYSQL_PWD={builder.Password}",
                    _endpoint.ContainerId!,
                    _endpoint.Engine == TestDatabaseEngine.MariaDb
                        ? "mariadb"
                        : "mysql",
                    $"--user={builder.UserID}",
                    builder.Database,
                ],
                MigrationDeploymentArtifacts.RepositoryRoot,
                environment: null,
                script,
                cancellationToken);
        }

        /// <summary>Counts the tables of this deployment's database with the given name.</summary>
        /// <param name="tableName">The table name.</param>
        /// <param name="cancellationToken">The token to observe while the query runs.</param>
        public async Task<long> CountTablesAsync(
            string tableName,
            CancellationToken cancellationToken
        )
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @name;";

            command.Parameters.AddWithValue("@name", tableName);

            return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
        }

        private Dictionary<string, string> ToolEnvironment() => new(StringComparer.Ordinal)
        {
            ["DOKA_MIGRATION_CONNECTION_STRING"] = _connectionString,
            ["DOKA_MIGRATION_SERVER_VERSION"] = _serverVersion,
        };
    }
}
