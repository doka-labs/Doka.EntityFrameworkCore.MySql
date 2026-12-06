namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class PaginationBenchmarks
{
    [ParamsSource(nameof(OffsetValues))]
    public int Offset { get; set; }

    public IEnumerable<int> OffsetValues() => BenchmarkProfiles.MeasuresCompleteMatrix()
        ?
        [
            0,
            100,
            500,
        ]
        : [100];

    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [Benchmark]
    public int PaginatedQuery()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .BasicEntities
            .AsNoTracking()
            .OrderBy(e => e.Id)
            .Skip(Offset)
            .Take(25)
            .Count();
    }
}
