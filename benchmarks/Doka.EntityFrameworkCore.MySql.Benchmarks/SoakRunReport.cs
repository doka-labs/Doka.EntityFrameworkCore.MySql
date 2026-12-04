namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class SoakRunReport
{
    public int SchemaVersion { get; init; } = 2;

    public string Kind { get; init; } = "performance-soak";

    public string ContractVersion { get; init; } = string.Empty;

    public string RunId { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Profile { get; init; } = string.Empty;

    public string Commit { get; init; } = string.Empty;

    public string SourceHash { get; init; } = string.Empty;

    public string RunnerClass { get; init; } = string.Empty;

    public DateTimeOffset GeneratedUtc { get; init; }

    public bool Success { get; init; }

    public List<SoakScenarioResult> Scenarios { get; init; } = [];
}
