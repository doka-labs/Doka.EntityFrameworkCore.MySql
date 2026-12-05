namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>
/// Verifies that the engineering scripts preserve their SDK and test-selection contracts.
/// </summary>
public sealed class EngineeringToolContractTests
{
    /// <summary>Verifies both routes into specification tests remain excluded from repository tests.</summary>
    [Fact]
    public void Repository_test_filter_excludes_both_specification_routes()
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();

        // Act
        var testRunner = File.ReadAllText(Path.Combine(repositoryRoot, "eng/testing/test.sh"));

        // Assert
        Assert.Contains(
            "FullyQualifiedName!~Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification."
            + "&Category!=Spec&Category!=Live",
            testRunner,
            StringComparison.Ordinal);

        Assert.DoesNotContain("Specification.&Category!=Live\"", testRunner, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies SDK validation accepts the exact repository version and rejects a different version.
    /// </summary>
    /// <param name="exactVersion">Whether the test executable reports the repository SDK version.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dotnet_guard_accepts_only_the_exact_repository_SDK(
        bool exactVersion
    )
    {
        // Arrange
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var repositoryRoot = FindRepositoryRoot();
        using var directory = new TemporaryDirectory();
        using var globalJson = JsonDocument.Parse(File.ReadAllText(Path.Combine(repositoryRoot, "global.json")));
        var requiredVersion = globalJson
            .RootElement
            .GetProperty("sdk")
            .GetProperty("version")
            .GetString();

        var fakeDotnet = Path.Combine(directory.Path, "dotnet");
        var reportedVersion = exactVersion
            ? requiredVersion
            : "10.0.999";

        WriteExecutable(fakeDotnet, $"#!/usr/bin/env bash\nprintf '%s\\n' '{reportedVersion}'\n");

        // Act
        var result = Run(
            repositoryRoot,
            Path.Combine(repositoryRoot, "eng/common/verify-dotnet.sh"),
            ("PATH", directory.Path + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH")));

        // Assert
        if (exactVersion)
        {
            Assert.Equal(0, result.ExitCode);
            Assert.Contains($"Using .NET SDK {requiredVersion}", result.StandardOutput, StringComparison.Ordinal);
        }
        else
        {
            Assert.NotEqual(0, result.ExitCode);
            Assert.Contains(
                $"requires the exact .NET SDK {requiredVersion}",
                result.StandardError,
                StringComparison.Ordinal);
        }
    }

    private static ProcessResult Run(
        string workingDirectory,
        string script,
        (string Name, string? Value) environment = default,
        params string[] arguments
    )
    {
        var startInfo = new ProcessStartInfo("bash")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };

        startInfo.ArgumentList.Add(script);
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (!string.IsNullOrEmpty(environment.Name))
        {
            startInfo.Environment[environment.Name] = environment.Value;
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start '{script}'.");

        var standardOutput = process.StandardOutput.ReadToEnd();
        var standardError = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return new ProcessResult(process.ExitCode, standardOutput, standardError);
    }

    private static void WriteExecutable(
        string path,
        string content
    )
    {
        File.WriteAllText(path, content);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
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

        throw new DirectoryNotFoundException("Repository root not found.");
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"doka-engineering-tool-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    private sealed record ProcessResult(
        int ExitCode,
        string StandardOutput,
        string StandardError
    );
}
