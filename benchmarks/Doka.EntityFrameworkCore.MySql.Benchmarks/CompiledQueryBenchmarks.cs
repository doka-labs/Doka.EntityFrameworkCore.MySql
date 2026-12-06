namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class CompiledQueryBenchmarks
{
    private static readonly Func<BenchmarkContext, int, IEnumerable<BasicBenchmarkEntity>> s_compiledQuery =
        EF.CompileQuery((BenchmarkContext ctx,
            int year) => ctx.BasicEntities.Where(e => e.CreatedAt.Year == year));

    [GlobalSetup]
    public void GlobalSetup() => BenchmarkEnvironment.EnsureInitialized();

    [Benchmark]
    public int CompiledQueryExecution()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return s_compiledQuery(context, 2024)
            .Count();
    }

    [Benchmark]
    public int DynamicQueryExecution()
    {
        using var context = BenchmarkEnvironment.CreateContext();

        return context.BasicEntities.Count(e => e.CreatedAt.Year == 2024);
    }
}
