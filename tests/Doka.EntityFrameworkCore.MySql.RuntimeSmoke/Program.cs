namespace Doka.EntityFrameworkCore.MySql.RuntimeSmoke;

public static partial class Program
{
    private const string RuntimeSmokeHost = "127.0.0.1";
    private const int RuntimeSmokePort = 33068;
    private const string RuntimeSmokeUser = "root";
    private const string RuntimeSmokePassword = "root_password";
    private const string BasicDatabaseName = "runtime_smoke_basic";
    private const string SpatialDatabaseName = "runtime_smoke_spatial";
    private static readonly MySqlServerVersion s_mySql84 = MySqlServerVersion.MySql(new Version(8, 4, 0));

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026",
        Justification =
            "The smoke app intentionally exercises the documented EF Core trimmed runtime path with compiled models.")]
    [UnconditionalSuppressMessage(
        "Aot",
        "IL3050",
        Justification =
            "The smoke app intentionally exercises the documented EF Core NativeAOT runtime path with compiled models.")]
    public static async Task<int> Main(
        string[] arguments
    )
    {
        if (arguments.Contains("--migration-handler-only", StringComparer.Ordinal))
        {
            VerifyMigrationOperationHandlerConformance();
            Console.WriteLine("Migration-operation handler package conformance OK.");
            return 0;
        }

        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            VerifyMigrationOperationHandlerConformance();
        }
        else
        {
            VerifyMigrationOperationHandlerApi();
        }

        var supportsQueryExecution = RuntimeFeature.IsDynamicCodeSupported;

        // WHY: Main has no cancellation input; helpers require an explicit token at this boundary.
        await RunBasicCompiledModelSmokeAsync(supportsQueryExecution, cancellationToken: CancellationToken.None);

        if (supportsQueryExecution)
        {
            await RunSpatialCompiledModelSmokeAsync(true, cancellationToken: CancellationToken.None);
        }

        Console.WriteLine("Runtime smoke OK.");

        return 0;
    }

    private static string CreateConnectionString(
        string databaseName
    )
    {
        var configuredConnectionString = Environment.GetEnvironmentVariable(
            "DOKA_RUNTIME_SMOKE_CONNECTION_STRING");

        if (!string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            // Release candidates own an isolated container on a dynamic port.
            // Replacing only the database keeps credentials and transport
            // options in the runner-owned connection contract.
            var configuredBuilder = new MySqlConnectionStringBuilder(configuredConnectionString)
            {
                Database = databaseName,
            };

            return configuredBuilder.ConnectionString;
        }

        return $"Server={RuntimeSmokeHost};Port={RuntimeSmokePort};"
            + $"Database={databaseName};User ID={RuntimeSmokeUser};"
            + $"Password={RuntimeSmokePassword};";
    }

    /// <summary>
    /// Recreates the runtime smoke database before schema setup.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="databaseName">The isolated database owned by the scenario.</param>
    private static async Task ResetDatabaseAsync(
        string databaseName,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var builder = new MySqlConnectionStringBuilder(CreateConnectionString(databaseName))
        {
            Database = string.Empty,
        };

        builder.Remove("Database");
        builder.Remove("Initial Catalog");

        await using var connection = new MySqlConnection(builder.ConnectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await ExecuteServerCommandAsync(
                connection,
                $"DROP DATABASE IF EXISTS `{databaseName}`;",
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        await ExecuteServerCommandAsync(
                connection,
                $"CREATE DATABASE `{databaseName}` CHARACTER SET utf8mb4;",
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Executes one runtime smoke administration command.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="connection">The connection used for the operation.</param>
    /// <param name="commandText">The server administration statement to execute.</param>
    private static async Task ExecuteServerCommandAsync(
        MySqlConnection connection,
        string commandText,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static string DelimitIdentifier(
        string identifier
    ) => $"`{identifier.Replace("`", "``", StringComparison.Ordinal)}`";
}
