namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class PerformanceTargetContract
{
    public string DisplayName { get; init; } = string.Empty;

    public string EngineFamily { get; init; } = string.Empty;

    public string ServerVersion { get; init; } = string.Empty;

    public int HostPort { get; init; }

    public string ServerImage { get; init; } = string.Empty;
}
