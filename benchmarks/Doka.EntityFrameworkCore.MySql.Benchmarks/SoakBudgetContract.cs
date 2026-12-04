namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class SoakBudgetContract
{
    public int HiloCacheMaximumEntries { get; init; }

    public int PooledBufferMaximumOutstanding { get; init; }

    public int ConnectionMaximumDelta { get; init; }

    public int MigrationLockMaximumHeld { get; init; }

    public long WorkingSetMaximumGrowthBytes { get; init; }

    public long ManagedHeapMaximumGrowthBytes { get; init; }

    public double MinimumThroughputRetentionRatio { get; init; }
}
