namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>Executes qualification recipes against isolated deterministic side effects.</summary>
public sealed partial class QualificationStageExecutionTests
{
    /// <summary>Runs the specification partition natively and reconciles only successful specification runs.</summary>
    /// <param name="target">The specification target, including the first-target admission checks.</param>
    /// <param name="fails">Whether specification execution fails.</param>
    [Theory]
    [InlineData("mariadb118", false)]
    [InlineData("mariadb118", true)]
    [InlineData("mysql84", false)]
    [InlineData("mysql84", true)]
    public void Specification_recipe_preserves_native_runner_and_failure_semantics(
        string target,
        bool fails
    )
    {
        // Arrange
        using var repository = new StageRepository();
        repository.Environment["DOKA_STUB_FAIL"] = fails
            ? "specification"
            : string.Empty;

        var results = Path.Combine(repository.Root, "artifacts/spec-tests", target);
        var project = Path.Combine(
            repository.Root,
            "tests/Doka.EntityFrameworkCore.MySql.Functional.Tests",
            "Doka.EntityFrameworkCore.MySql.Functional.Tests.csproj");

        // Act
        var result = repository.RunStage("test-spec-target.sh", target, $"artifacts/spec-tests/{target}");

        // Assert
        Assert.Equal(
            fails
                ? 31
                : 0,
            result.ExitCode);

        Assert.Equal("verify-dotnet", repository.Events[0]);
        var calls = repository
            .DotnetCalls
            .Where(static arguments => arguments[0] == "test")
            .ToArray();

        Assert.Equal(
            target == "mysql84"
                ? 2
                : 1,
            calls.Length);

        Assert.All(calls, arguments => AssertNativeTestArguments(arguments, project));
        var evidence = repository
            .Events
            .Where(static entry => entry.StartsWith("spec-env|", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal(calls.Length, evidence.Length);
        Assert.All(evidence, entry => Assert.Equal($"spec-env|{target}|{results}/test-database-evidence.json", entry));
        if (target == "mysql84")
        {
            Assert.Equal("spec-contract", repository.Events[1]);
            Assert.Equal("spec-discovery", repository.Events[2]);
            Assert.Equal("FullyQualifiedName~SpecDispositionContractTests", ArgumentAfter(calls[0], "--filter"));
        }
        else
        {
            Assert.DoesNotContain("spec-contract", repository.Events);
            Assert.DoesNotContain("spec-discovery", repository.Events);
        }

        var command = calls[^1];
        Assert.Equal(results, ArgumentAfter(command, "--results-directory"));
        Assert.Equal(
            "FullyQualifiedName~Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification."
            + "|Category=Spec|Category=Live",
            ArgumentAfter(command, "--filter"));

        Assert.Contains("--coverlet", command);
        Assert.Equal("cobertura", ArgumentAfter(command, "--coverlet-output-format"));
        Assert.Matches($"^spec-{target}-[A-Za-z0-9]+$", ArgumentAfter(command, "--coverlet-file-prefix"));
        Assert.Contains("--report-xunit-trx", command);
        Assert.Equal("spec-tests.trx", ArgumentAfter(command, "--report-xunit-trx-filename"));

        Assert.Equal(!fails, repository.Events.Contains($"reconcile|{target}|{results}", StringComparer.Ordinal));
    }

    /// <summary>Stops first-target qualification when admission, disposition, or reconciliation fails.</summary>
    /// <param name="failure">The first-target phase whose failure must propagate.</param>
    [Theory]
    [InlineData("contract")]
    [InlineData("discovery")]
    [InlineData("disposition")]
    [InlineData("reconciliation")]
    public void Specification_recipe_preserves_first_target_gate_failures(
        string failure
    )
    {
        // Arrange
        using var repository = new StageRepository();
        repository.Environment["DOKA_STUB_FAIL"] = failure;
        var results = Path.Combine(repository.Root, "artifacts/spec-tests/mysql84");
        var expectedTestCount = failure switch
        {
            "contract" or "discovery" => 0,
            "disposition" => 1,
            "reconciliation" => 2,
            _ => throw new InvalidOperationException($"Unknown failure '{failure}'."),
        };

        // Act
        var result = repository.RunStage("test-spec-target.sh", "mysql84", "artifacts/spec-tests/mysql84");

        // Assert
        Assert.Equal(31, result.ExitCode);
        Assert.Equal("verify-dotnet", repository.Events[0]);
        Assert.Equal("spec-contract", repository.Events[1]);
        Assert.Equal(failure != "contract", repository.Events.Contains("spec-discovery", StringComparer.Ordinal));
        var calls = repository
            .DotnetCalls
            .Where(static arguments => arguments[0] == "test")
            .ToArray();

        Assert.Equal(expectedTestCount, calls.Length);
        if (calls.Length > 0)
        {
            Assert.Equal("FullyQualifiedName~SpecDispositionContractTests", ArgumentAfter(calls[0], "--filter"));
        }

        var reconciliation = $"reconcile|mysql84|{results}";
        Assert.Equal(failure == "reconciliation", repository.Events.Contains(reconciliation, StringComparer.Ordinal));
        if (failure == "reconciliation")
        {
            Assert.Equal(reconciliation, repository.Events.Last());
        }
    }
}
