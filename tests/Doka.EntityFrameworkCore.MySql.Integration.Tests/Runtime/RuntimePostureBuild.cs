using System.Runtime.InteropServices;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Restores the runtime smoke applications once for the host's runtime identifier into a build tree of its own and
/// runs and publishes them for the cases of <see cref="RuntimePostureTests" />.
/// </summary>
public sealed class RuntimePostureBuild : IDisposable
{
    internal const string ProviderSmoke = "Doka.EntityFrameworkCore.MySql.RuntimeSmoke";
    internal const string CacheSmoke = "Doka.Caching.MySql.RuntimeSmoke";

    private static readonly string s_repositoryRoot = MigrationDeploymentArtifacts.RepositoryRoot;

    private readonly Lazy<Task<string>> _restore;

    private readonly string _root = Directory
        .CreateTempSubdirectory("doka-runtime-posture-")
        .FullName;

    /// <summary>Prepares the lazily restored build tree.</summary>
    public RuntimePostureBuild()
    {
        _restore = new Lazy<Task<string>>(
            () => RestoreAsync(CancellationToken.None),
            LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>Removes the build tree and the published applications.</summary>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Runs a smoke application from its project, untrimmed.</summary>
    /// <param name="application">The name of the smoke application.</param>
    /// <param name="connectionString">The server the application connects to.</param>
    /// <param name="cancellationToken">The token to observe while the application builds and runs.</param>
    internal async Task<TestProcessResult> RunAsync(
        string application,
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await _restore.Value;

        return await TestProcess.RunAsync(
            "dotnet",
            [
                "run", "--project", ProjectPath(application), "--configuration", "Release", "--no-restore",
                "--disable-build-servers", $"-p:ArtifactsPath={_root}",
            ],
            s_repositoryRoot,
            SmokeEnvironment(connectionString),
            standardInput: null,
            cancellationToken);
    }

    /// <summary>Publishes a smoke application self-contained and runs the published executable.</summary>
    /// <param name="application">The name of the smoke application.</param>
    /// <param name="nativeAot">Whether to compile ahead of time instead of trimming the managed application.</param>
    /// <param name="connectionString">The server the application connects to.</param>
    /// <param name="cancellationToken">The token to observe while the application is published and runs.</param>
    internal async Task<TestProcessResult> PublishAndRunAsync(
        string application,
        bool nativeAot,
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await _restore.Value;
        var output = Path.Combine(
            _root,
            "published",
            $"{application}-{(nativeAot ? "aot" : "trimmed")}");

        string[] mode = nativeAot
            ? ["-p:PublishAot=true"]
            : ["-p:PublishTrimmed=true", "-p:TrimMode=full"];

        var publish = await TestProcess.RunAsync(
            "dotnet",
            [
                "publish", ProjectPath(application), "--configuration", "Release",
                "--runtime", RuntimeInformation.RuntimeIdentifier, "--self-contained", "true", .. mode,
                "-o", output, "--no-restore", "--disable-build-servers", $"-p:ArtifactsPath={_root}",
            ],
            s_repositoryRoot,
            environment: null,
            standardInput: null,
            cancellationToken);

        if (publish.ExitCode != 0)
        {
            return publish;
        }

        // WHY: Publishing alone does not show a provider path the trimmer removed; only the published executable
        // does.
        return await TestProcess.RunAsync(
            Path.Combine(output, application),
            [],
            s_repositoryRoot,
            SmokeEnvironment(connectionString),
            standardInput: null,
            cancellationToken);
    }

    /// <summary>Returns the state of the source tree as Git reports it.</summary>
    /// <param name="cancellationToken">The token to observe while Git runs.</param>
    internal static async Task<string> ReadSourceStatusAsync(
        CancellationToken cancellationToken
    )
    {
        var result = await TestProcess.RunAsync(
            "git",
            ["status", "--porcelain", "--untracked-files=all"],
            s_repositoryRoot,
            environment: null,
            standardInput: null,
            cancellationToken);

        Assert.True(result.ExitCode == 0, result.Output);

        return result.Output;
    }

    private async Task<string> RestoreAsync(
        CancellationToken cancellationToken
    )
    {
        // WHY: NuGet applies a custom lock path only to the directly restored project; recursively restored project
        // references could still write runtime-specific targets into the committed lock files. The graph is
        // restored in dependency order with recursion off and one disposable lock file per project.
        foreach (var project in new[]
            {
                Path.Combine("src", "Doka.EntityFrameworkCore.MySql", "Doka.EntityFrameworkCore.MySql.csproj"),
                Path.Combine(
                    "src",
                    "Doka.EntityFrameworkCore.MySql.NetTopologySuite",
                    "Doka.EntityFrameworkCore.MySql.NetTopologySuite.csproj"),
                ProjectPath(ProviderSmoke),
                Path.Combine("src", "Doka.Caching.MySql", "Doka.Caching.MySql.csproj"),
                ProjectPath(CacheSmoke),
            })
        {
            var name = Path.GetFileNameWithoutExtension(project);
            var result = await TestProcess.RunAsync(
                "dotnet",
                [
                    "restore", project, "--runtime", RuntimeInformation.RuntimeIdentifier, "--disable-build-servers",
                    $"-p:ArtifactsPath={_root}",
                    $"-p:NuGetLockFilePath={Path.Combine(_root, "locks", $"{name}.packages.lock.json")}",
                    "-p:RestoreRecursive=false",
                    $"-p:PublishAot={(name == CacheSmoke ? "true" : "false")}",
                ],
                s_repositoryRoot,
                environment: null,
                standardInput: null,
                cancellationToken);

            Assert.True(result.ExitCode == 0, result.Output);
        }

        return _root;
    }

    private static string ProjectPath(
        string application
    ) => Path.Combine("eng", "runtime-smoke", application, $"{application}.csproj");

    private static Dictionary<string, string> SmokeEnvironment(
        string connectionString
    ) => new(StringComparer.Ordinal)
    {
        ["DOKA_RUNTIME_SMOKE_CONNECTION_STRING"] = connectionString,
    };
}
