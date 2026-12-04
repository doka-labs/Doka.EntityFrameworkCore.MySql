namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal static partial class PerformanceGate
{
    private static int ValidateControls(
        JsonElement controls,
        JsonElement requiredTargets,
        IReadOnlyList<BenchmarkObservation> observations,
        string target,
        List<string> invalid,
        List<string> regressions,
        List<string> diagnostics,
        PerformanceEvaluationMode mode
    )
    {
        var count = 0;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var control in controls.EnumerateArray())
        {
            count++;
            var id = RequiredString(control, "id");
            if (!ids.Add(id))
            {
                invalid.Add($"Performance contract repeats BenchmarkDotNet control '{id}'.");
                continue;
            }

            var maximum = ReadControlMaximum(control, requiredTargets, target, id, invalid);
            var type = RequiredString(control, "type");
            var method = RequiredString(control, "method");
            var measured = SelectSingleObservation(observations, type, method, id, invalid);
            if (measured is null
                || maximum is null)
            {
                continue;
            }

            var metric = RequiredString(control, "metric");
            double actual;
            switch (metric)
            {
                case "allocatedBytes":
                    actual = measured.AllocatedBytes;
                    break;
                case "meanRatio":
                case "allocationRatio":
                    var baselineMethod = RequiredString(control, "baselineMethod");
                    var baseline = SelectSingleObservation(observations, type, baselineMethod, id, invalid);
                    if (baseline is null)
                    {
                        continue;
                    }

                    var numerator = metric == "meanRatio"
                        ? measured.Mean
                        : measured.AllocatedBytes;

                    var denominator = metric == "meanRatio"
                        ? baseline.Mean
                        : baseline.AllocatedBytes;

                    if (denominator == 0)
                    {
                        if (numerator != 0)
                        {
                            invalid.Add($"Control '{id}' has a zero baseline for non-zero evidence.");
                            continue;
                        }

                        actual = 0;
                    }
                    else
                    {
                        actual = numerator / denominator;
                    }

                    break;
                default:
                    invalid.Add($"Control '{id}' declares unsupported metric '{metric}'.");
                    continue;
            }

            AddMaximumRegression(
                id,
                metric,
                actual,
                maximum.Value,
                SelectViolations(mode, metric, regressions, diagnostics));
        }

        return count;
    }

    private static double? ReadControlMaximum(
        JsonElement control,
        JsonElement requiredTargets,
        string target,
        string id,
        List<string> invalid
    )
    {
        var maximum = default(JsonProperty);
        var maximumCount = 0;
        foreach (var property in control.EnumerateObject())
        {
            if (property.Name is "maximum" or "maximumByTarget")
            {
                maximum = property;
                maximumCount++;
            }
        }

        if (maximumCount != 1)
        {
            invalid.Add($"Control '{id}' requires exactly one maximum or maximumByTarget property.");
            return null;
        }

        if (maximum.NameEquals("maximum"))
        {
            return ReadMaximum(maximum.Value, id, "maximum", invalid);
        }

        if (maximum.Value.ValueKind != JsonValueKind.Object)
        {
            invalid.Add($"Control '{id}' maximumByTarget must be an object.");
            return null;
        }

        var initialErrorCount = invalid.Count;
        var targetNames = new HashSet<string>(StringComparer.Ordinal);
        double? selectedMaximum = null;
        foreach (var entry in maximum.Value.EnumerateObject())
        {
            if (!targetNames.Add(entry.Name))
            {
                invalid.Add($"Control '{id}' maximumByTarget repeats target '{entry.Name}'.");
            }

            if (!requiredTargets.TryGetProperty(entry.Name, out _))
            {
                invalid.Add($"Control '{id}' maximumByTarget declares unknown target '{entry.Name}'.");
            }

            var value = ReadMaximum(entry.Value, id, $"maximumByTarget/{entry.Name}", invalid);
            if (entry.NameEquals(target))
            {
                selectedMaximum = value;
            }
        }

        foreach (var requiredTarget in requiredTargets.EnumerateObject())
        {
            if (!targetNames.Contains(requiredTarget.Name))
            {
                invalid.Add($"Control '{id}' maximumByTarget is missing target '{requiredTarget.Name}'.");
            }
        }

        return invalid.Count == initialErrorCount
            ? selectedMaximum
            : null;
    }

    private static double? ReadMaximum(
        JsonElement element,
        string id,
        string property,
        List<string> invalid
    )
    {
        if (element.ValueKind == JsonValueKind.Number
            && element.TryGetDouble(out var maximum)
            && double.IsFinite(maximum)
            && maximum >= 0)
        {
            return maximum;
        }

        invalid.Add($"Control '{id}' {property} must be a finite nonnegative number.");
        return null;
    }
}
