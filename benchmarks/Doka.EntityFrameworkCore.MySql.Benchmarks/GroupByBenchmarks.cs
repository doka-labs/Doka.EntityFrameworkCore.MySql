namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class GroupByBenchmarks
{
    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [Benchmark]
    public int GroupByWithCount()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .BasicEntities
            .AsNoTracking()
            .GroupBy(e => e.CreatedAt.Year)
            .Select(g => new
            {
                Year = g.Key,
                Count = g.Count(),
            })
            .Count();
    }
}
