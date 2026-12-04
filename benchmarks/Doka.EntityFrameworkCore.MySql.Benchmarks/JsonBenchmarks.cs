namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class JsonBenchmarks
{
    [ParamsSource(nameof(RowCountValues))]
    public int RowCount { get; set; }

    public IEnumerable<int> RowCountValues() => BenchmarkProfiles.JsonRowCounts();

    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [Benchmark]
    public List<string> ReadJsonPayloads()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .BasicEntities
            .AsNoTracking()
            .OrderBy(entity => entity.Id)
            .Select(entity => entity.Payload)
            .Take(RowCount)

            // WHY: Keep this benchmark's explicit eager materialization and allocation path.
            // ReSharper disable once UseCollectionExpression
            .ToList();
    }
}
