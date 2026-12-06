namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Generates the migration scripts and the migration bundle of the MigrationsWorkflow sample once for the cases of
/// <see cref="MigrationDeploymentTests" /> and removes them afterwards.
/// </summary>
public sealed class MigrationDeploymentArtifacts : IDisposable
{
#if DEBUG
    internal const string Configuration = "Debug";
#else
    internal const string Configuration = "Release";
#endif

    private const string Context =
        "Doka.EntityFrameworkCore.MySql.Examples.MigrationsWorkflow.MigrationWorkflowContext";

    private static readonly Lazy<Task> s_toolRestore = new(
        static () => RestoreToolsAsync(CancellationToken.None),
        LazyThreadSafetyMode.ExecutionAndPublication);

    private readonly string _directory = Directory
        .CreateTempSubdirectory("doka-migration-deployment-")
        .FullName;

    private readonly ConcurrentDictionary<IntegrationDatabaseTarget, Lazy<Task<MigrationScripts>>> _scripts = new();
    private readonly Lazy<Task<string>> _bundle;

    /// <summary>Prepares the lazily built artifacts.</summary>
    public MigrationDeploymentArtifacts()
    {
        _bundle = new Lazy<Task<string>>(
            () => BuildBundleAsync(CancellationToken.None),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    internal static string RepositoryRoot { get; } = FindRepositoryRoot();

    internal static string Project { get; } = Path.Combine(
        RepositoryRoot,
        "samples",
        "MigrationsWorkflow",
        "MigrationsWorkflow.csproj");

    /// <summary>Removes the generated scripts and the bundle.</summary>
    public void Dispose() => Directory.Delete(_directory, recursive: true);

    /// <summary>Returns the normal and the idempotent script generated for one engine.</summary>
    /// <param name="target">The engine whose profile shapes the scripts.</param>
    /// <param name="cancellationToken">The token to observe while a script is generated.</param>
    internal Task<MigrationScripts> GetScriptsAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // WHY: Several cases of one engine use the same scripts; generating them starts the EF Core tools twice.
        return _scripts
            .GetOrAdd(
                target,
                key => new Lazy<Task<MigrationScripts>>(
                    () => GenerateScriptsAsync(key, CancellationToken.None),
                    LazyThreadSafetyMode.ExecutionAndPublication))
            .Value;
    }

    /// <summary>Returns the path of the migration bundle, building it on first use.</summary>
    /// <param name="cancellationToken">The token to observe before the shared build is awaited.</param>
    internal Task<string> GetBundleAsync(
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        return _bundle.Value;
    }

    /// <summary>Runs one EF Core tools command against the sample project.</summary>
    /// <param name="arguments">The command and its own options.</param>
    /// <param name="serverVersion">The server version the design-time factory uses, or null for its default.</param>
    /// <param name="cancellationToken">The token to observe while the tools run.</param>
    /// <param name="environment">Further environment variables of the tools process.</param>
    internal static async Task<TestProcessResult> RunEfAsync(
        IReadOnlyList<string> arguments,
        string? serverVersion,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? environment = null
    )
    {
        await s_toolRestore.Value;

        var variables = new Dictionary<string, string>(StringComparer.Ordinal);
        if (environment is not null)
        {
            foreach (var (name, value) in environment)
            {
                variables[name] = value;
            }
        }

        if (serverVersion is not null)
        {
            variables["DOKA_MIGRATION_SERVER_VERSION"] = serverVersion;
        }

        return await TestProcess.RunAsync(
            "dotnet",
            [
                "tool", "run", "dotnet-ef", "--", .. arguments,
                "--project", Project,
                "--startup-project", Project,
                "--context", Context,
                "--configuration", Configuration,
                "--no-build",
                "--no-color",
            ],
            RepositoryRoot,
            variables,
            standardInput: null,
            cancellationToken);
    }

    private static async Task RestoreToolsAsync(
        CancellationToken cancellationToken
    )
    {
        var result = await TestProcess.RunAsync(
            "dotnet",
            ["tool", "restore"],
            RepositoryRoot,
            environment: null,
            standardInput: null,
            cancellationToken);

        Assert.True(result.ExitCode == 0, result.Output);
    }

    private async Task<MigrationScripts> GenerateScriptsAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        var serverVersion = IntegrationTestEnvironment
            .CreateRequest(target)
            .ServerVersionToken;

        var directory = Path.Combine(_directory, target.ToString());
        Directory.CreateDirectory(directory);
        var scripts = new MigrationScripts(
            Path.Combine(directory, "migration.sql"),
            Path.Combine(directory, "migration-idempotent.sql"));

        var normal = await RunEfAsync(
            ["migrations", "script", "--output", scripts.Normal],
            serverVersion,
            cancellationToken);

        Assert.True(normal.ExitCode == 0, normal.Output);

        var idempotent = await RunEfAsync(
            ["migrations", "script", "--idempotent", "--output", scripts.Idempotent],
            serverVersion,
            cancellationToken);

        Assert.True(idempotent.ExitCode == 0, idempotent.Output);

        return scripts;
    }

    private async Task<string> BuildBundleAsync(
        CancellationToken cancellationToken
    )
    {
        var bundle = Path.Combine(_directory, "efbundle");
        var statusBefore = await ReadSourceStatusAsync(cancellationToken);

        // WHY: The bundle restores the referenced projects for a runtime identifier. Its own lock root keeps that
        // restore from rewriting the committed lock files, and the status comparison proves it.
        var result = await RunEfAsync(
            ["migrations", "bundle", "--force", "--output", bundle],
            serverVersion: null,
            cancellationToken,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["DokaIsolatedNuGetLockRoot"] = Path.Combine(_directory, "locks"),
            });

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal(statusBefore, await ReadSourceStatusAsync(cancellationToken));

        return bundle;
    }

    private static async Task<string> ReadSourceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        var result = await TestProcess.RunAsync(
            "git",
            ["status", "--porcelain", "--untracked-files=all"],
            RepositoryRoot,
            environment: null,
            standardInput: null,
            cancellationToken);

        Assert.True(result.ExitCode == 0, result.Output);

        return result.Output;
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
