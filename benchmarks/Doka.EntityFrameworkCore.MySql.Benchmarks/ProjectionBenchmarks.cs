namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class ProjectionBenchmarks
{
    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [Benchmark]
    public List<BasicBenchmarkEntity> FullEntityMaterialization()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .BasicEntities
            .AsNoTracking()
            .Take(100)

            // WHY: Keep this benchmark's explicit eager materialization and allocation path.
            // ReSharper disable once UseCollectionExpression
            .ToList();
    }

    [Benchmark]
    public List<BenchmarkProjection> AnonymousProjectionMaterialization()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .BasicEntities
            .AsNoTracking()
            .OrderBy(entity => entity.Id)
            .Select(entity => new BenchmarkProjection
            {
                Id = entity.Id,
                Name = entity.Name,
            })
            .Take(100)

            // WHY: Keep this benchmark's explicit eager materialization and allocation path.
            // ReSharper disable once UseCollectionExpression
            .ToList();
    }
}
