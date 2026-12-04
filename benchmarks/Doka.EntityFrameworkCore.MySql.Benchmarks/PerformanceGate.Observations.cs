namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal static partial class PerformanceGate
{
    /// <summary>Reads every benchmark of the reports and requires them to come from one host environment.</summary>
    private static List<BenchmarkObservation> ReadObservations(
        string[] reports,
        List<string> invalid
    )
    {
        List<BenchmarkObservation> observations = [];
        string? hostIdentity = null;
        foreach (var report in reports.Order(StringComparer.Ordinal))
        {
            using var reportDocument = JsonDocument.Parse(File.ReadAllText(report));
            var root = reportDocument.RootElement;
            var reportHostIdentity = ReadHostIdentity(root.GetProperty("HostEnvironmentInfo"), report, invalid);
            if (hostIdentity is null)
            {
                hostIdentity = reportHostIdentity;
            }
            else if (!string.Equals(hostIdentity, reportHostIdentity, StringComparison.Ordinal))
            {
                invalid.Add($"BenchmarkDotNet report '{report}' was produced by another host environment.");
            }

            foreach (var benchmark in root
                .GetProperty("Benchmarks")
                .EnumerateArray())
            {
                observations.Add(ReadObservation(benchmark, report));
            }
        }

        return observations;
    }

    private static BenchmarkObservation ReadObservation(
        JsonElement benchmark,
        string report
    )
    {
        var statistics = benchmark.GetProperty("Statistics");
        var values = statistics
            .GetProperty("OriginalValues")
            .EnumerateArray()
            .Select(static value => value.GetDouble())
            .ToArray();

        if (values.Length == 0
            || values.Any(value => !double.IsFinite(value) || value <= 0))
        {
            throw new InvalidDataException($"BenchmarkDotNet report '{report}' has no finite positive samples.");
        }

        var memory = benchmark.GetProperty("Memory");
        var sampleCount = statistics
            .GetProperty("N")
            .GetInt32();

        var reportedMean = RequiredDouble(statistics, "Mean");
        var recomputedMean = values.Average();
        var meanTolerance = 1e-9 * Math.Max(1, Math.Abs(recomputedMean));
        if (sampleCount != values.Length
            || !double.IsFinite(reportedMean)
            || reportedMean <= 0
            || Math.Abs(reportedMean - recomputedMean) > meanTolerance)
        {
            throw new InvalidDataException(
                $"BenchmarkDotNet report '{report}' carries statistics that " + "do not match its raw samples.");
        }

        var observation = new BenchmarkObservation(
            RequiredString(benchmark, "Type"),
            RequiredString(benchmark, "Method"),
            RequiredString(benchmark, "FullName"),
            sampleCount,
            recomputedMean,
            values,
            RequiredDouble(memory, "BytesAllocatedPerOperation"),
            RequiredDouble(memory, "Gen2Collections"));

        if (observation.SampleCount <= 0
            || !double.IsFinite(observation.AllocatedBytes)
            || observation.AllocatedBytes < 0
            || !double.IsFinite(observation.Gen2Collections)
            || observation.Gen2Collections < 0)
        {
            throw new InvalidDataException($"BenchmarkDotNet report '{report}' contains invalid statistics.");
        }

        return observation;
    }

    private static string ReadHostIdentity(
        JsonElement host,
        string report,
        List<string> invalid
    )
    {
        if (host
            .GetProperty("HasAttachedDebugger")
            .GetBoolean())
        {
            invalid.Add($"BenchmarkDotNet report '{report}' was measured with an attached debugger.");
        }

        return string.Join(
            '|',
            RequiredString(host, "BenchmarkDotNetVersion"),
            RequiredString(host, "OsVersion"),
            RequiredString(host, "ProcessorName"),
            RequiredString(host, "RuntimeVersion"),
            RequiredString(host, "Architecture"),
            RequiredString(host, "Configuration"));
    }

    private static BenchmarkObservation? SelectSingleObservation(
        IReadOnlyList<BenchmarkObservation> observations,
        string type,
        string method,
        string controlId,
        List<string> invalid
    )
    {
        var matches = observations
            .Where(observation => observation.Type == type && observation.Method == method)
            .ToArray();

        if (matches.Length != 1)
        {
            invalid.Add($"Control '{controlId}' expected one {type}.{method} result, found {matches.Length}.");
            return null;
        }

        return matches[0];
    }

    private static string? ReadQuotedParameter(
        string fullName,
        string parameterName
    )
    {
        var prefix = $"{parameterName}: \"";
        var start = fullName.IndexOf(prefix, StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        start += prefix.Length;
        var end = fullName.IndexOf('"', start);
        return end < 0
            ? null
            : fullName[start..end];
    }

    private sealed record BenchmarkObservation(
        string Type,
        string Method,
        string FullName,
        int SampleCount,
        double Mean,
        IReadOnlyList<double> OriginalValues,
        double AllocatedBytes,
        double Gen2Collections
    );
}
