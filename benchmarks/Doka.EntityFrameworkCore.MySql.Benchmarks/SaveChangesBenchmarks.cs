namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class SaveChangesBenchmarks
{
    [ParamsSource(nameof(EntityCountValues))]
    public int EntityCount { get; set; }

    public IEnumerable<int> EntityCountValues() => BenchmarkProfiles.SaveChangesEntityCounts();

    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [IterationSetup]
    public void IterationSetup() => BenchmarkEnvironment.ResetSaveChangesTable();

    [Benchmark]
    public int SaveChangesTrackedEntities()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        for (var index = 0; index < EntityCount; index++)
        {
            context.SaveChangeEntities.Add(
                new SaveChangeBenchmarkEntity
                {
                    Name = $"savechanges-{index}",
                });
        }

        return context.SaveChanges();
    }
}
