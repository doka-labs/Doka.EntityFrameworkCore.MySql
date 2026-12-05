namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Runs every database-backed sample as the program a reader starts and verifies that it leaves a database it
/// does not own untouched.
/// </summary>
/// <remarks>
/// WHY: A sample replaces the database name of its connection string with a name of its own before it creates and
/// deletes a database. The sentinel database is the one the connection string names, so a sample that skipped the
/// replacement would delete it.
/// </remarks>
[IntegrationDatabaseTest]
[Collection(ProcessWideIntegrationTestGroup.Name)]
public sealed class SampleExecutionTests
{
    private const string SentinelDatabase = "doka_example_sentinel";

    private static readonly string[] s_samples =
    [
        "BulkOperations",
        "CharSetAndCollation",
        "CrudOperations",
        "DistributedCache",
        "DockerIntegration",
        "GeneratedColumns",
        "GettingStarted",
        "GuidFormats",
        "InheritancePatterns",
        "JsonColumns",
        "MultiTenancy",
        "PerformanceBestPractices",
        "Relationships",
        "SpatialQueries",
        "TemporalTablesAndCtes",
    ];

    /// <summary>Supplies every sample for every supported engine selected for this run.</summary>
    public static IEnumerable<TheoryDataRow<string, string>> SampleCases() => IntegrationTestEnvironment
        .GetSupportedTargets()
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .SelectMany(static target => s_samples.Select(sample => new TheoryDataRow<string, string>(
            target.ToString(),
            sample)));

    /// <summary>Verifies that a sample exits successfully and does not touch the database it was pointed at.</summary>
    /// <param name="targetName">The engine the sample runs against.</param>
    /// <param name="sample">The sample project.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SampleCases))]
    public async Task Sample_runs_to_completion_and_leaves_the_configured_database_untouched(
        string targetName,
        string sample
    )
    {
        // Arrange
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
        var connectionString = new MySqlConnectionStringBuilder(
            IntegrationTestEnvironment.GetBaseConnectionString(target))
        {
            Database = string.Empty,
        };

        await using var connection = new MySqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync(CancellationToken.None);
        await ExecuteAsync(
            connection,
            $"""
            CREATE DATABASE IF NOT EXISTS `{SentinelDatabase}`;
            CREATE TABLE IF NOT EXISTS `{SentinelDatabase}`.Sentinel (Id INT PRIMARY KEY);
            DELETE FROM `{SentinelDatabase}`.Sentinel;
            INSERT INTO `{SentinelDatabase}`.Sentinel (Id) VALUES (1);
            """,
            CancellationToken.None);

        connectionString.Database = SentinelDatabase;

        // Act
        var (exitCode, output) = await RunSampleAsync(
            sample,
            targetName.ToLowerInvariant(),
            connectionString.ConnectionString,
            CancellationToken.None);

        // Assert
        Assert.True(exitCode == 0, $"{sample} exited with code {exitCode} on {targetName}:{Environment.NewLine}{output}");
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM `{SentinelDatabase}`.Sentinel WHERE Id = 1;";
        Assert.Equal(1L, await command.ExecuteScalarAsync(CancellationToken.None));
    }

    private static async Task ExecuteAsync(
        MySqlConnection connection,
        string commandText,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<(int ExitCode, string Output)> RunSampleAsync(
        string sample,
        string target,
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        var repositoryRoot = FindRepositoryRoot();
        var executablePath = Path.Combine(
            repositoryRoot,
            "artifacts",
            "bin",
            sample,
#if DEBUG
            "debug",
#else
            "release",
#endif
            $"{sample}.dll");

        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException("The sample was not built with the integration tests.", executablePath);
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
        startInfo.Environment["DOKA_EXAMPLE_DATABASE_TARGET"] = target;
        startInfo.Environment["DOKA_EXAMPLE_CONNECTION_STRING"] = connectionString;

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"The sample {sample} could not be started.");

        // WHY: Both pipes drain while the process runs; a full pipe would block the sample.
        var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardError = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        return (process.ExitCode, await standardOutput + await standardError);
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

        throw new DirectoryNotFoundException("Unable to locate the Doka.EntityFrameworkCore.MySql repository root.");
    }
}
