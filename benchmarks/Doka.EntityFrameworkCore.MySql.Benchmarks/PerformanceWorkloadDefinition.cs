namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class PerformanceWorkloadDefinition
{
    public string Id { get; init; } = string.Empty;

    public string Family { get; init; } = string.Empty;

    public bool Smoke { get; init; }

    public int OperationsPerSample { get; init; } = 1;
}
