namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class SpatialBenchmarks
{
    private readonly Point _referencePoint = new(13.4050, 52.5200) { SRID = 4326 };

    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [Benchmark]
    public List<SpatialBenchmarkEntity> MaterializeDistanceSphereRows()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context
            .SpatialEntities
            .AsNoTracking()
            .Where(entity => EF.Functions.DistanceSphere(entity.Location, _referencePoint) < 250000d)
            .Take(100)

            // WHY: Keep this benchmark's explicit eager materialization and allocation path.
            // ReSharper disable once UseCollectionExpression
            .ToList();
    }
}
