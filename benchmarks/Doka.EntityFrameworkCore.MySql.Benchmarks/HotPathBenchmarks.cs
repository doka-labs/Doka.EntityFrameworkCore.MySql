namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class HotPathBenchmarks
{
    [ParamsSource(nameof(RowCountValues))]
    public int RowCount { get; set; }

    public IEnumerable<int> RowCountValues() => BenchmarkProfiles.HotPathRowCounts();

    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [Benchmark]
    public int HotQueryThroughput()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .BasicEntities
            .AsNoTracking()
            .Where(entity => entity.CreatedAt.Year == 2024)
            .Take(RowCount)
            .Count();
    }

    [Benchmark]
    public List<BasicBenchmarkEntity> MaterializeRows()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .BasicEntities
            .AsNoTracking()
            .OrderBy(entity => entity.Id)
            .Take(RowCount)

            // WHY: Keep this benchmark's explicit eager materialization and allocation path.
            // ReSharper disable once UseCollectionExpression
            .ToList();
    }
}
