namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>
/// Measures end-to-end HiLo inserts across concurrent contexts against the live
/// benchmark target.
/// </summary>
[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 1, iterationCount: 3)]
public class HiLoBulkInsertBenchmarks : IDisposable
{
    private HiLoBenchmarkDatabase _database = null!;

    public void Dispose()
    {
        // WHY: Dispose can run before the setup assigned this field.
        // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
        _database?.Dispose();
        GC.SuppressFinalize(this);
    }

    [GlobalSetup]
    public void GlobalSetup() => _database = new HiLoBenchmarkDatabase();

    /// <summary>
    /// Resets the database and HiLo state before each measurement iteration.
    /// </summary>
    [IterationSetup]

    // WHY: BenchmarkDotNet does not supply a cancellation token to iteration hooks.
    public void IterationSetup() => _database.Reset(CancellationToken.None);

    [GlobalCleanup]
    public void GlobalCleanup() => Dispose();

    [Benchmark]
    public Task<int> BulkInsertAcrossTenContexts() => _database.InsertAsync(
        contextCount: 10,
        rowCount: 100,
        CancellationToken.None);
}
