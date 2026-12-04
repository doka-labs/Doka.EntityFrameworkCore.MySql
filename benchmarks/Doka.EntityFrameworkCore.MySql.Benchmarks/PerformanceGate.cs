namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>Evaluates raw reports while separating enforced budgets from host-sensitive diagnostics.</summary>
internal static partial class PerformanceGate
{
    /// <summary>Identifies unusable evidence separately from a measured budget regression.</summary>
    internal const int InvalidEvidenceExitCode = 78;

    /// <summary>Evaluates retained evidence and emits diagnostic and rejecting findings separately.</summary>
    /// <param name="contractPath">The reviewed performance contract.</param>
    /// <param name="reportsDirectory">The raw BenchmarkDotNet report directory.</param>
    /// <param name="target">The exact engine target in the contract.</param>
    /// <param name="profile">The required measurement profile.</param>
    /// <param name="soakPath">Optional soak evidence required by the selected profile.</param>
    /// <param name="mode">The accepted policy identity; hardware-sensitive thresholds remain diagnostic.</param>
    /// <returns>Zero on success, one for a regression, or 78 for invalid evidence.</returns>
    public static int Run(
        string contractPath,
        string reportsDirectory,
        string target,
        string profile,
        string? soakPath,
        PerformanceEvaluationMode mode = PerformanceEvaluationMode.AllocationsOnly
    )
    {
        var result = Evaluate(contractPath, reportsDirectory, target, profile, soakPath, mode);
        foreach (var diagnostic in result.Diagnostics)
        {
            Console.WriteLine($"DIAGNOSTIC (not enforced): {diagnostic}");
        }

        foreach (var error in result.InvalidEvidence)
        {
            Console.Error.WriteLine($"INVALID: {error}");
        }

        foreach (var regression in result.Regressions)
        {
            Console.Error.WriteLine($"REGRESSION: {regression}");
        }

        if (result.InvalidEvidence.Count > 0)
        {
            Console.Error.WriteLine("Performance evidence is invalid.");

            return InvalidEvidenceExitCode;
        }

        if (result.Regressions.Count > 0)
        {
            Console.Error.WriteLine("Performance budgets regressed.");

            return 1;
        }

        Console.WriteLine(
            $"Performance gate passed for {target}/{profile} ({mode}): "
            + $"{result.WorkloadCount} workloads and {result.ControlCount} controls.");

        return 0;
    }

    /// <summary>Validates complete evidence before enforcing allocation and resource budgets.</summary>
    /// <param name="contractPath">The reviewed performance contract.</param>
    /// <param name="reportsDirectory">The raw BenchmarkDotNet report directory.</param>
    /// <param name="target">The exact engine target in the contract.</param>
    /// <param name="profile">The required measurement profile.</param>
    /// <param name="soakPath">Optional soak evidence required by the selected profile.</param>
    /// <param name="mode">The accepted policy identity; diagnostic violations do not hide invalid evidence.</param>
    /// <returns>Measured coverage, invalid evidence, enforced regressions and nonrejecting diagnostics.</returns>
    public static PerformanceGateResult Evaluate(
        string contractPath,
        string reportsDirectory,
        string target,
        string profile,
        string? soakPath,
        PerformanceEvaluationMode mode = PerformanceEvaluationMode.AllocationsOnly
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contractPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(reportsDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        ArgumentException.ThrowIfNullOrWhiteSpace(profile);

        _ = PerformanceEvaluationPolicy.IsDiagnostic(mode, "allocatedBytes");

        using var contractDocument = JsonDocument.Parse(File.ReadAllText(contractPath));
        var contract = contractDocument.RootElement;
        List<string> invalid = [];
        List<string> regressions = [];
        List<string> diagnostics = [];
        if (RequiredInt(contract, "schemaVersion") != 11)
        {
            invalid.Add("Performance contract schemaVersion must be 11.");
        }

        var contractVersion = RequiredString(contract, "contractVersion");
        var targets = contract.GetProperty("requiredTargets");
        if (!targets.TryGetProperty(target, out _))
        {
            invalid.Add($"Performance contract does not define target '{target}'.");
        }

        var profiles = contract.GetProperty("profiles");
        if (!profiles.TryGetProperty(profile, out var profileContract))
        {
            invalid.Add($"Performance contract does not define profile '{profile}'.");

            return new PerformanceGateResult(0, 0, invalid, regressions, diagnostics);
        }

        var definitions = ReadWorkloadDefinitions(contract, profile, invalid);

        var reports = Directory.Exists(reportsDirectory)
            ? Directory.GetFiles(reportsDirectory, "*-report-full.json", SearchOption.AllDirectories)
            : [];

        if (reports.Length == 0)
        {
            invalid.Add($"No BenchmarkDotNet full JSON report exists below '{reportsDirectory}'.");

            return new PerformanceGateResult(0, 0, invalid, regressions, diagnostics);
        }

        var observations = ReadObservations(reports, invalid);

        ValidateWorkloads(
            definitions,
            contract.GetProperty("familyBudgets"),
            observations,
            target,
            invalid,
            regressions,
            diagnostics,
            mode);

        var controlCount = ValidateControls(
            contract.GetProperty("benchmarkDotNetControls"),
            targets,
            observations,
            target,
            invalid,
            regressions,
            diagnostics,
            mode);

        var soakRequired = profileContract
            .GetProperty("soakRequired")
            .GetBoolean();

        if (soakRequired && string.IsNullOrWhiteSpace(soakPath))
        {
            invalid.Add($"Performance profile '{profile}' requires soak evidence.");
        }
        else if (!string.IsNullOrWhiteSpace(soakPath))
        {
            ValidateSoak(
                soakPath,
                contractVersion,
                target,
                profile,
                contract.GetProperty("soakBudgets"),
                invalid,
                regressions,
                diagnostics,
                mode);
        }

        return new PerformanceGateResult(definitions.Length, controlCount, invalid, regressions, diagnostics);
    }

    private static List<string> SelectViolations(
        PerformanceEvaluationMode mode,
        string metric,
        List<string> regressions,
        List<string> diagnostics
    ) => PerformanceEvaluationPolicy.IsDiagnostic(mode, metric)
        ? diagnostics
        : regressions;

    private static double Percentile(
        double[] sortedValues,
        double percentile
    )
    {
        var position = (sortedValues.Length - 1) * percentile;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        if (lower == upper)
        {
            return sortedValues[lower];
        }

        return sortedValues[lower] + (sortedValues[upper] - sortedValues[lower]) * (position - lower);
    }

    private static int RequiredInt(
        JsonElement element,
        string property
    ) => element
        .GetProperty(property)
        .GetInt32();

    private static string RequiredString(
        JsonElement element,
        string property
    ) => element
            .GetProperty(property)
            .GetString()
        ?? throw new InvalidDataException($"Performance property '{property}' is null.");

    private static double RequiredDouble(
        JsonElement element,
        string property
    ) => element
        .GetProperty(property)
        .GetDouble();
}
