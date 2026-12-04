namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>
/// Verifies engineering scripts preserve their SDK, benchmark selection, and vulnerability-audit contracts.
/// </summary>
public sealed class EngineeringToolContractTests
{
    private static readonly string[] s_auditSources = ["https://api.nuget.org/v3/index.json"];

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

    /// <summary>Uses the repository coverage tool and preserves errors even when a global tool exists.</summary>
    /// <param name="restoreExitCode">The declared local tool's restore result.</param>
    /// <param name="generatorExitCode">The declared local generator's result.</param>
    /// <param name="expectedExitCode">The expected merge-script result.</param>
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(7, 0, 7)]
    [InlineData(0, 17, 17)]
    public void Coverage_merge_uses_the_manifest_tool_and_preserves_failures(
        int restoreExitCode,
        int generatorExitCode,
        int expectedExitCode
    )
    {
        // Arrange
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var repositoryRoot = FindRepositoryRoot();
        using var directory = new TemporaryDirectory();
        var input = Path.Combine(directory.Path, "input");
        var output = Path.Combine(directory.Path, "output");
        Directory.CreateDirectory(input);
        File.WriteAllText(Path.Combine(input, "coverage.cobertura.xml"), "<coverage />");
        WriteExecutable(
            Path.Combine(directory.Path, "dotnet"),
            $$"""
            #!/usr/bin/env bash
            set -euo pipefail
            tool_root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
            case "$*" in
                "run --project "*) exit 0 ;;
                "tool restore")
                    echo restore >> "${tool_root}/events"
                    exit {{restoreExitCode}}
                    ;;
                "tool run reportgenerator "*)
                    echo manifest-generator >> "${tool_root}/events"
                    if [[ "{{generatorExitCode}}" != "0" ]]; then
                        exit {{generatorExitCode}}
                    fi

                    for argument in "$@"; do
                        if [[ "${argument}" == -targetdir:* ]]; then
                            printf '<coverage />' > "${argument#-targetdir:}/Cobertura.xml"
                        fi
                    done
                    ;;
                *) exit 42 ;;
            esac
            """);

        WriteExecutable(
            Path.Combine(directory.Path, "reportgenerator"),
            """
            #!/usr/bin/env bash
            tool_root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
            echo global-generator >> "${tool_root}/events"
            exit 99
            """);

        // Act
        var result = Run(
            repositoryRoot,
            Path.Combine(repositoryRoot, "eng/quality/merge-coverage.sh"),
            ("PATH", directory.Path + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH")),
            input,
            output);

        // Assert
        Assert.Equal(expectedExitCode, result.ExitCode);
        var events = File.ReadAllText(Path.Combine(directory.Path, "events"));

        Assert.DoesNotContain("global-generator", events, StringComparison.Ordinal);
        Assert.Contains("restore", events, StringComparison.Ordinal);
        Assert.Equal(restoreExitCode == 0, events.Contains("manifest-generator", StringComparison.Ordinal));
        Assert.Equal(expectedExitCode == 0, File.Exists(Path.Combine(output, "coverage.cobertura.xml")));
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

    /// <summary>
    /// Verifies a complete vulnerability audit without findings passes the gate.
    /// </summary>
    [Fact]
    public void Vulnerability_gate_accepts_a_complete_clean_audit()
    {
        // Arrange
        var document = new
        {
            version = 1,
            parameters = "--vulnerable --include-transitive",
            sources = s_auditSources,
            projects = new[] { new { path = "/repo/src/Provider/Provider.csproj" } },
        };

        // Act
        var result = RunVulnerabilityGate(document);

        // Assert
        Assert.Equal(0, result.ExitCode);
        Assert.Equal("0", result.StandardOutput.Trim());
    }

    /// <summary>
    /// Verifies transitive package vulnerabilities fail the audit gate.
    /// </summary>
    [Fact]
    public void Vulnerability_gate_rejects_findings()
    {
        // Arrange
        var document = new
        {
            version = 1,
            parameters = "--vulnerable --include-transitive",
            sources = s_auditSources,
            projects = new[]
            {
                new
                {
                    path = "/repo/src/Provider/Provider.csproj",
                    frameworks = new[]
                    {
                        new
                        {
                            framework = "net11.0",
                            transitivePackages = new[]
                            {
                                new
                                {
                                    id = "Vulnerable.Package",
                                    resolvedVersion = "1.0.0",
                                    vulnerabilities = new[]
                                    {
                                        new
                                        {
                                            severity = "High",
                                            advisoryurl = "https://example.invalid/a",
                                        },
                                    },
                                },
                            },
                        },
                    },
                },
            },
        };

        // Act
        var vulnerable = RunVulnerabilityGate(document);

        // Assert
        Assert.NotEqual(0, vulnerable.ExitCode);
        Assert.Contains("vulnerable package entries", vulnerable.StandardError, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies an audit that omits transitive dependencies fails the completeness contract.
    /// </summary>
    [Fact]
    public void Vulnerability_gate_rejects_incomplete_audits()
    {
        // Arrange
        var document = new
        {
            version = 1,
            parameters = "--vulnerable",
            projects = new[] { new { path = "/repo/src/Provider/Provider.csproj" } },
        };

        // Act
        var incomplete = RunVulnerabilityGate(document);

        // Assert
        Assert.NotEqual(0, incomplete.ExitCode);
        Assert.Contains("--include-transitive", incomplete.StandardError, StringComparison.Ordinal);
    }

    private static ProcessResult RunVulnerabilityGate<T>(
        T document
    )
    {
        var repositoryRoot = FindRepositoryRoot();
        using var directory = new TemporaryDirectory();
        var audit = Path.Combine(directory.Path, "audit.json");
        File.WriteAllText(audit, JsonSerializer.Serialize(document));

        return Run(
            repositoryRoot,
            Path.Combine(repositoryRoot, "eng/quality/check-vulnerability-audit.sh"),
            default,
            audit,
            "/repo/src/Provider/Provider.csproj");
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
