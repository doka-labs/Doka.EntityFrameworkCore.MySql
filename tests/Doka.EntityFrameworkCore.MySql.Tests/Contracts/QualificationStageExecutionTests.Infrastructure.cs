namespace Doka.EntityFrameworkCore.MySql.Tests;

public sealed partial class QualificationStageExecutionTests
{
    private static ProcessResult Run(
        string root,
        string script,
        IReadOnlyDictionary<string, string>? environment = null,
        params string[] arguments
    )
    {
        var start = new ProcessStartInfo("bash")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        start.ArgumentList.Add(script);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        if (environment is not null)
        {
            foreach (var (name, value) in environment)
            {
                start.Environment[name] = value;
            }
        }

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException($"Could not start '{script}'.");

        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();

        // WHY: These synchronous contract tests wait for completion while both redirected pipes drain asynchronously.
        // ReSharper disable once MethodHasAsyncOverload
        process.WaitForExit();

        return new ProcessResult(
            process.ExitCode,
            stdout
                .GetAwaiter()
                .GetResult(),
            stderr
                .GetAwaiter()
                .GetResult());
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

    /// <summary>Requires exactly one option and returns its unsplit argument value.</summary>
    private static string ArgumentAfter(
        string[] arguments,
        string option
    )
    {
        var index = Array.IndexOf(arguments, option);
        Assert.Equal(1, arguments.Count(argument => argument == option));
        Assert.InRange(index, 0, arguments.Length - 2);

        return arguments[index + 1];
    }

    /// <summary>Checks the named project selection of the native runner without flattening arguments.</summary>
    private static void AssertNativeTestArguments(
        string[] arguments,
        string project
    )
    {
        Assert.Equal("test", arguments[0]);
        Assert.Contains("--no-build", arguments);
        Assert.Contains("--no-restore", arguments);
        Assert.Equal("--project", arguments[1]);
        Assert.Equal(project, ArgumentAfter(arguments, "--project"));
    }

    private sealed record ProcessResult(
        int ExitCode,
        string StandardOutput,
        string StandardError
    );

    /// <summary>Runs delivered recipes in a private checkout while replacing only external side effects.</summary>
    private sealed class StageRepository : IDisposable
    {
        /// <summary>Copies recipes and installs private stubs without touching shared build outputs.</summary>
        public StageRepository()
        {
            Root = Path.Combine(Path.GetTempPath(), $"doka-qualification-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Root);

            // WHY: Recipes resolve symlinks with pwd -P; exact path assertions need the same checkout identity.
            var canonicalRoot = Run(Root, "-c", null, "pwd -P");
            Assert.Equal(0, canonicalRoot.ExitCode);
            Root = canonicalRoot.StandardOutput.Trim();
            Environment = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["PATH"] =
                    Path.Combine(Root, "bin") + Path.PathSeparator + System.Environment.GetEnvironmentVariable("PATH"),
                ["DOKA_STUB_ROOT"] = Root,
            };

            Write(
                "eng/testing/test-spec-target.sh",
                File.ReadAllText(Path.Combine(FindRepositoryRoot(), "eng/testing", "test-spec-target.sh")));

            Write(
                "eng/common/verify-dotnet.sh",
                """
                #!/usr/bin/env bash
                printf 'verify-dotnet\n' >> "${DOKA_STUB_ROOT}/events"
                """,
                executable: true);

            Write(
                "eng/testing/check-spec-contract.sh",
                """
                #!/usr/bin/env bash
                set -euo pipefail
                printf 'spec-contract\n' >> "${DOKA_STUB_ROOT}/events"
                if [[ "${DOKA_STUB_FAIL:-}" == contract ]]; then exit 31; fi
                """);

            Write(
                "eng/testing/check-spec-discovery.sh",
                """
                #!/usr/bin/env bash
                set -euo pipefail
                printf 'spec-discovery\n' >> "${DOKA_STUB_ROOT}/events"
                if [[ "${DOKA_STUB_FAIL:-}" == discovery ]]; then exit 31; fi
                """);

            Write(
                "eng/testing/check-spec-results.sh",
                """
                #!/usr/bin/env bash
                set -euo pipefail
                printf 'reconcile|%s|%s\n' "$1" "$2" >> "${DOKA_STUB_ROOT}/events"
                if [[ "${DOKA_STUB_FAIL:-}" == reconciliation ]]; then exit 31; fi
                """);

            Write("bin/git", "#!/usr/bin/env bash\nprintf '%040d\\n' 1\n", executable: true);
            Write(
                "bin/docker",
                """
                #!/usr/bin/env bash
                printf '{"services":{"mysql84":{"image":"mysql:8.4.13@sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}}}\n'
                """,
                executable: true);

            // WHY: Preserve each argument separately so a flattened log cannot hide broken quoting.
            Write(
                "bin/dotnet",
                """
                #!/usr/bin/env bash
                set -euo pipefail
                printf 'call\n' >> "${DOKA_STUB_ROOT}/dotnet-arguments"
                printf 'argument|%s\n' "$@" >> "${DOKA_STUB_ROOT}/dotnet-arguments"
                printf 'dotnet|%s\n' "$*" >> "${DOKA_STUB_ROOT}/events"
                command="$1"
                shift
                case "${command}" in
                    test)
                        printf 'spec-env|%s|%s\n' "${DOKA_SPEC_TEST_TARGET}" \
                            "${DOKA_TEST_DATABASE_EVIDENCE_FILE}" >> "${DOKA_STUB_ROOT}/events"
                        if [[ "$*" == *"FullyQualifiedName~SpecDispositionContractTests"* ]]; then
                            if [[ "${DOKA_STUB_FAIL:-}" == disposition ]]; then exit 31; fi
                        elif [[ "${DOKA_STUB_FAIL:-}" == specification ]]; then
                            exit 31
                        fi
                        report_directory=""
                        coverage_prefix=""
                        while (( $# > 0 )); do
                            case "$1" in
                                --results-directory) report_directory="$2"; shift ;;
                                --coverlet-file-prefix) coverage_prefix="$2"; shift ;;
                            esac
                            shift
                        done
                        if [[ -n "${coverage_prefix}" && "${DOKA_STUB_MISSING:-}" != coverage ]]; then
                            mkdir -p "${report_directory}"
                            printf '<coverage />' > "${report_directory}/${coverage_prefix}.coverage.cobertura.123.xml"
                            if [[ "${DOKA_STUB_DUPLICATE:-}" == coverage ]]; then
                                printf '<coverage />' > "${report_directory}/${coverage_prefix}.coverage.cobertura.456.xml"
                            fi
                        fi
                        ;;
                    *) exit 42 ;;
                esac
                """,
                executable: true);
        }

        /// <summary>Gets the isolated checkout root.</summary>
        public string Root { get; }

        /// <summary>Gets process settings controlling external stub outcomes.</summary>
        public Dictionary<string, string> Environment { get; }

        /// <summary>Gets side effects recorded by external stubs in execution order.</summary>
        public string[] Events => File.Exists(Path.Combine(Root, "events"))
            ? File.ReadAllLines(Path.Combine(Root, "events"))
            : [];

        /// <summary>Gets dotnet invocations with the original argument boundaries preserved.</summary>
        public string[][] DotnetCalls => ReadArgumentCalls("dotnet");

        /// <summary>Removes only this test's private checkout.</summary>
        public void Dispose() => Directory.Delete(Root, recursive: true);

        /// <summary>Runs one copied delivered recipe with this fixture's process environment.</summary>
        public ProcessResult RunStage(
            string script,
            params string[] arguments
        ) => Run(Root, Path.Combine(Root, "eng/testing", script), Environment, arguments);

        /// <summary>Writes an isolated fixture file, optionally marking it executable.</summary>
        public void Write(
            string relative,
            string content,
            bool executable = false
        )
        {
            var path = Path.Combine(Root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            if (executable && !OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        /// <summary>Reads per-argument records without splitting arguments that contain spaces.</summary>
        private string[][] ReadArgumentCalls(
            string tool
        )
        {
            var path = Path.Combine(Root, $"{tool}-arguments");
            if (!File.Exists(path))
            {
                return [];
            }

            List<List<string>> calls = [];
            foreach (var line in File.ReadLines(path))
            {
                if (line == "call")
                {
                    calls.Add([]);
                }
                else
                {
                    Assert.StartsWith("argument|", line, StringComparison.Ordinal);
                    Assert.NotEmpty(calls);
                    calls[^1]
                        .Add(line["argument|".Length..]);
                }
            }

            return calls
                .Select(static call => call.ToArray())
                .ToArray();
        }
    }
}
