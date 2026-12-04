namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal static partial class PerformanceGate
{
    private static void ValidateSoak(
        string soakPath,
        string contractVersion,
        string target,
        string profile,
        JsonElement budgets,
        List<string> invalid,
        List<string> regressions,
        List<string> diagnostics,
        PerformanceEvaluationMode mode
    )
    {
        var report = PerformanceReportWriter.Read<SoakRunReport>(soakPath);
        if (report.SchemaVersion != 2
            || report.Kind != "performance-soak"
            || report.ContractVersion != contractVersion
            || report.Target != target
            || report.Profile != profile)
        {
            invalid.Add("Soak evidence does not match the current performance identity.");
            return;
        }

        var expected = CreateSoakRequirements(budgets);

        var scenarios = new Dictionary<string, SoakScenarioResult>(StringComparer.Ordinal);
        foreach (var scenario in report.Scenarios)
        {
            if (!scenarios.TryAdd(scenario.Id, scenario))
            {
                invalid.Add($"Soak evidence repeats scenario '{scenario.Id}'.");
            }
        }

        foreach (var unexpected in scenarios.Keys.Except(expected.Keys, StringComparer.Ordinal))
        {
            invalid.Add($"Soak evidence contains undeclared scenario '{unexpected}'.");
        }

        var anyScenarioRegressed = false;
        foreach (var (id, requirements) in expected)
        {
            if (!scenarios.TryGetValue(id, out var scenario))
            {
                invalid.Add($"Soak evidence is missing scenario '{id}'.");
                continue;
            }

            var complete = true;
            var scenarioRegressed = false;
            foreach (var requirement in requirements)
            {
                if (!scenario.Metrics.TryGetValue(requirement.Metric, out var actual))
                {
                    invalid.Add($"Soak evidence is missing '{id}/{requirement.Metric}'.");
                    complete = false;
                    continue;
                }

                if (!double.IsFinite(actual))
                {
                    invalid.Add($"Soak metric '{id}/{requirement.Metric}' is not finite.");
                    complete = false;
                    continue;
                }

                var failed = requirement.Minimum
                    ? actual < requirement.Limit
                    : actual > requirement.Limit;

                if (failed)
                {
                    scenarioRegressed = true;
                    SelectViolations(mode, requirement.Metric, regressions, diagnostics)
                        .Add(
                            $"{id} {requirement.Metric} is {actual:G17}; required "
                            + $"{(requirement.Minimum ? "minimum" : "maximum")} {requirement.Limit:G17}.");
                }
            }

            anyScenarioRegressed |= scenarioRegressed;
            if (complete && scenario.Success == scenarioRegressed)
            {
                invalid.Add($"Soak scenario '{id}' success flag contradicts its raw metrics.");
            }
        }

        // WHY: Success describes the raw full-budget measurement, including
        // diagnostic thresholds. It must not be rewritten to match hosted policy.
        if (report.Success == anyScenarioRegressed)
        {
            invalid.Add("Soak evidence success flag contradicts its raw scenarios.");
        }
    }

    /// <summary>Lists the metrics every soak scenario must report and the limit each takes from the budgets.</summary>
    private static Dictionary<string, SoakRequirement[]> CreateSoakRequirements(
        JsonElement budgets
    )
    {
        return new Dictionary<string, SoakRequirement[]>(StringComparer.Ordinal)
        {
            ["soak.hilo-cache-bound"] =
            [
                new SoakRequirement("cacheEntries", RequiredDouble(budgets, "hiloCacheMaximumEntries"), false),
            ],
            ["soak.pooled-buffer-return"] =
            [
                new SoakRequirement(
                    "outstandingBuffers",
                    RequiredDouble(budgets, "pooledBufferMaximumOutstanding"),
                    false),
            ],
            ["soak.connection-cleanup"] =
            [
                new SoakRequirement(
                    "connectionDelta",
                    RequiredDouble(budgets, "connectionMaximumDelta"),
                    false),
            ],
            ["soak.migration-lock-cleanup"] =
            [
                new SoakRequirement("heldLocks", RequiredDouble(budgets, "migrationLockMaximumHeld"), false),
            ],
            ["soak.working-set-stabilization"] =
            [
                new SoakRequirement(
                    "workingSetGrowthBytes",
                    RequiredDouble(budgets, "workingSetMaximumGrowthBytes"),
                    false),
                new SoakRequirement(
                    "managedHeapGrowthBytes",
                    RequiredDouble(budgets, "managedHeapMaximumGrowthBytes"),
                    false),
            ],
            ["soak.concurrent-throughput-retention"] =
            [
                new SoakRequirement(
                    "throughputRetentionRatio",
                    RequiredDouble(budgets, "minimumThroughputRetentionRatio"),
                    true),
            ],
        };
    }

    private sealed record SoakRequirement(
        string Metric,
        double Limit,
        bool Minimum
    );
}
