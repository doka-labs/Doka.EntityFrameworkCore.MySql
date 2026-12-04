namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal static partial class PerformanceGate
{
    /// <summary>Reads the workloads the profile selects and reports an empty or repeated selection.</summary>
    private static WorkloadDefinition[] ReadWorkloadDefinitions(
        JsonElement contract,
        string profile,
        List<string> invalid
    )
    {
        var definitions = contract
            .GetProperty("workloads")
            .EnumerateArray()
            .Select(ReadWorkloadDefinition)
            .Where(definition => profile != BenchmarkProfiles.SmokeProfile || definition.Smoke)
            .ToArray();

        if (definitions.Length == 0)
        {
            invalid.Add($"Performance profile '{profile}' selects no workloads.");
        }

        var duplicateDefinitions = definitions
            .GroupBy(static definition => definition.Id, StringComparer.Ordinal)
            .Where(static group => group.Count() > 1)
            .Select(static group => group.Key);

        foreach (var duplicate in duplicateDefinitions)
        {
            invalid.Add($"Performance contract repeats workload '{duplicate}'.");
        }

        return definitions;
    }

    private static void ValidateWorkloads(
        IReadOnlyList<WorkloadDefinition> definitions,
        JsonElement familyBudgets,
        IReadOnlyList<BenchmarkObservation> observations,
        string target,
        List<string> invalid,
        List<string> regressions,
        List<string> diagnostics,
        PerformanceEvaluationMode mode
    )
    {
        var byId = IndexWorkloadObservations(observations, target, invalid);

        var expectedIds = definitions
            .Select(static definition => definition.Id)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var unexpected in byId.Keys.Except(expectedIds, StringComparer.Ordinal))
        {
            invalid.Add($"BenchmarkDotNet reports undeclared workload '{unexpected}'.");
        }

        foreach (var definition in definitions)
        {
            if (!byId.TryGetValue(definition.Id, out var observation))
            {
                invalid.Add($"BenchmarkDotNet report is missing workload '{definition.Id}'.");
                continue;
            }

            if (definition.OperationsPerInvoke <= 0)
            {
                invalid.Add($"Workload '{definition.Id}' has no positive operation batch.");
                continue;
            }

            if (!familyBudgets.TryGetProperty(definition.Family, out var budget))
            {
                invalid.Add($"Workload '{definition.Id}' references unknown family '{definition.Family}'.");
                continue;
            }

            CompareWithBudget(definition, observation, budget, mode, regressions, diagnostics);
        }
    }

    /// <summary>Indexes the provider workload observations by workload ID and reports a wrong target or a repeated ID.</summary>
    private static Dictionary<string, BenchmarkObservation> IndexWorkloadObservations(
        IReadOnlyList<BenchmarkObservation> observations,
        string target,
        List<string> invalid
    )
    {
        var workloadObservations = observations
            .Where(static observation => observation is
            {
                Type: nameof(ProviderWorkloadBenchmarks), Method: nameof(ProviderWorkloadBenchmarks.Execute),
            })
            .ToArray();

        var byId = new Dictionary<string, BenchmarkObservation>(StringComparer.Ordinal);
        foreach (var observation in workloadObservations)
        {
            var actualTarget = ReadQuotedParameter(observation.FullName, nameof(ProviderWorkloadBenchmarks.Target));
            if (!string.Equals(actualTarget, target, StringComparison.Ordinal))
            {
                invalid.Add(
                    $"Provider workload report carries target '{actualTarget ?? "<missing>"}', "
                    + $"expected '{target}'.");
            }

            var workloadId = ReadQuotedParameter(observation.FullName, nameof(ProviderWorkloadBenchmarks.WorkloadId));
            if (workloadId is null)
            {
                invalid.Add("Provider workload report omits its WorkloadId parameter.");
                continue;
            }

            if (!byId.TryAdd(workloadId, observation))
            {
                invalid.Add($"BenchmarkDotNet reports workload '{workloadId}' more than once.");
            }
        }

        return byId;
    }

    /// <summary>Compares the per-operation percentiles, allocations and collections of one workload with its family budget.</summary>
    private static void CompareWithBudget(
        WorkloadDefinition definition,
        BenchmarkObservation observation,
        JsonElement budget,
        PerformanceEvaluationMode mode,
        List<string> regressions,
        List<string> diagnostics
    )
    {
        var sorted = observation
            .OriginalValues
            .Order()
            .ToArray();

        var median = Percentile(sorted, 0.5) / definition.OperationsPerInvoke;
        var p95 = Percentile(sorted, 0.95) / definition.OperationsPerInvoke;
        var p99 = Percentile(sorted, 0.99) / definition.OperationsPerInvoke;
        var allocated = observation.AllocatedBytes / definition.OperationsPerInvoke;
        AddMaximumRegression(
            definition.Id,
            "medianNanoseconds",
            median,
            RequiredDouble(budget, "medianNanoseconds"),
            SelectViolations(mode, "medianNanoseconds", regressions, diagnostics));

        AddMaximumRegression(
            definition.Id,
            "p95Nanoseconds",
            p95,
            RequiredDouble(budget, "p95Nanoseconds"),
            SelectViolations(mode, "p95Nanoseconds", regressions, diagnostics));

        AddMaximumRegression(
            definition.Id,
            "p99Nanoseconds",
            p99,
            RequiredDouble(budget, "p99Nanoseconds"),
            SelectViolations(mode, "p99Nanoseconds", regressions, diagnostics));

        AddMaximumRegression(
            definition.Id,
            "allocatedBytes",
            allocated,
            RequiredDouble(budget, "allocatedBytes"),
            SelectViolations(mode, "allocatedBytes", regressions, diagnostics));

        AddMaximumRegression(
            definition.Id,
            "gen2CollectionsPer1000",
            observation.Gen2Collections,
            RequiredDouble(budget, "gen2CollectionsPer1000"),
            SelectViolations(mode, "gen2CollectionsPer1000", regressions, diagnostics));
    }

    private static WorkloadDefinition ReadWorkloadDefinition(
        JsonElement definition
    ) => new(
        RequiredString(definition, "id"),
        RequiredString(definition, "family"),
        definition.TryGetProperty("smoke", out var smoke) && smoke.GetBoolean(),
        definition.TryGetProperty("operationsPerSample", out var operations)
            ? operations.GetInt32()
            : 1);

    private static void AddMaximumRegression(
        string id,
        string metric,
        double actual,
        double maximum,
        List<string> regressions
    )
    {
        if (!double.IsFinite(actual)
            || !double.IsFinite(maximum)
            || maximum < 0)
        {
            throw new InvalidDataException($"Performance metric '{id}/{metric}' is malformed.");
        }

        if (actual > maximum)
        {
            regressions.Add($"{id} {metric} is {actual:G17}; maximum {maximum:G17}.");
        }
    }

    private sealed record WorkloadDefinition(
        string Id,
        string Family,
        bool Smoke,
        int OperationsPerInvoke
    );
}
