namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>
/// Measures the bounded HiLo state-cache hit path independently of database I/O.
/// </summary>
[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class HiLoStateCacheBenchmarks
{
    private const string SequenceName = "bench_hilo_seq";
    private const int BlockSize = 10;

    private static readonly MySqlDatabaseIdentity s_databaseIdentity = new(
        "benchmark-server",
        3306,
        "benchmark-database",
        "benchmark-user",
        MySqlConnectionProtocol.Sockets,
        string.Empty);

    [GlobalSetup]
    public void GlobalSetup() => _ = MySqlHiLoStateCache.GetOrCreate(s_databaseIdentity, SequenceName, BlockSize);

    [Benchmark]
    public object ResolveCachedHiLoState()
        => MySqlHiLoStateCache.GetOrCreate(s_databaseIdentity, SequenceName, BlockSize);
}
