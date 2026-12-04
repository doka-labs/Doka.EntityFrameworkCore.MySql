namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class PerformanceProfileContract
{
    public int SoakIterations { get; init; }

    public int SoakConcurrency { get; init; }

    public bool SoakRequired { get; init; }
}
