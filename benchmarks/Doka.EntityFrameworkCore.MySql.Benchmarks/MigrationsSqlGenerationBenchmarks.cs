namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class MigrationsSqlGenerationBenchmarks
{
    private MigrationCorpusDto _corpus = null!;

    [GlobalSetup]
    public void GlobalSetup() => _corpus = BenchmarkCorpora.LoadMigrationCorpus();

    [Benchmark]
    public int GenerateMigrationSqlCorpus()
    {
        var commandCount = 0;

        foreach (var diff in _corpus.Diffs)
        {
            using var sourceContext = CreateSourceContext(diff.Id);
            using var targetContext = CreateTargetContext(diff.Id);
            var differ = targetContext.GetService<IMigrationsModelDiffer>();
            var migrationsSqlGenerator = targetContext.GetService<IMigrationsSqlGenerator>();
            var operations = differ.GetDifferences(
                sourceContext
                    .GetService<IDesignTimeModel>()
                    .Model
                    .GetRelationalModel(),
                targetContext
                    .GetService<IDesignTimeModel>()
                    .Model
                    .GetRelationalModel());

            var commands = migrationsSqlGenerator.Generate(operations, targetContext.Model);
            commandCount += commands.Count;
        }

        return commandCount;
    }

    private static DbContext CreateSourceContext(
        string scenarioId
    ) => scenarioId switch
    {
        "empty-to-rich" => new EmptyMigrationContext(BenchmarkEnvironment.CreateOptions<EmptyMigrationContext>()),
        "rich-to-spatial" => new RichMigrationContext(BenchmarkEnvironment.CreateOptions<RichMigrationContext>()),
        _ => throw new InvalidOperationException($"Unknown migration scenario '{scenarioId}'."),
    };

    private static DbContext CreateTargetContext(
        string scenarioId
    ) => scenarioId switch
    {
        "empty-to-rich" => new RichMigrationContext(BenchmarkEnvironment.CreateOptions<RichMigrationContext>()),
        "rich-to-spatial" => new SpatialMigrationContext(BenchmarkEnvironment.CreateOptions<SpatialMigrationContext>()),
        _ => throw new InvalidOperationException($"Unknown migration scenario '{scenarioId}'."),
    };
}
