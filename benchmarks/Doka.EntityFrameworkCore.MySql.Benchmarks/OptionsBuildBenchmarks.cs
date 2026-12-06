namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class OptionsBuildBenchmarks
{
    [Benchmark]
    public object BuildProviderOptions()
    {
        return new DbContextOptionsBuilder<BenchmarkContext>().UseMySql(
                BenchmarkEnvironment.CreateConnectionString(BenchmarkEnvironment.DatabaseNameValue),
                BenchmarkEnvironment.ServerVersionValue,
                mySqlOptions => mySqlOptions.UseNetTopologySuite())
            .Options;
    }
}
