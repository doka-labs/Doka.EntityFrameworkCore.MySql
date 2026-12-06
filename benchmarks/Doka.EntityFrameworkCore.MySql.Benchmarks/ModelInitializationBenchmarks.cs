namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class ModelInitializationBenchmarks
{
    private DbContextOptions<BenchmarkContext> _warmOptions = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        BenchmarkEnvironment.EnsureInitialized();
        _warmOptions = BenchmarkEnvironment.CreateOptions<BenchmarkContext>();

        using var context = new BenchmarkContext(_warmOptions);
        _ = context.Model;
    }

    [Benchmark]
    public int InitializeColdModel()
    {
        var options = BenchmarkEnvironment.CreateOptions<BenchmarkContext>(serviceProviderCaching: false);
        using var context = new BenchmarkContext(options);

        return context
            .Model
            .GetEntityTypes()
            .Count();
    }

    [Benchmark]
    public int AccessWarmModel()
    {
        using var context = new BenchmarkContext(_warmOptions);

        return context
            .Model
            .GetEntityTypes()
            .Count();
    }
}
