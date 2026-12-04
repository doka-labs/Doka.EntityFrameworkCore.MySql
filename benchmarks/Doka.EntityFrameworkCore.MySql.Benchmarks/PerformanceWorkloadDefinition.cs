namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>Declares how the provider workload benchmark runs one registered workload.</summary>
/// <param name="Id">The identifier the workload is registered under in the catalog.</param>
/// <param name="Smoke">Whether the workload also runs in the smoke profile.</param>
/// <param name="OperationsPerSample">The number of executions one measured invocation performs.</param>
internal sealed record PerformanceWorkloadDefinition(
    string Id,
    bool Smoke = false,
    int OperationsPerSample = 1
)
{
    /// <summary>Gets every workload the provider workload benchmark measures.</summary>
    internal static IReadOnlyList<PerformanceWorkloadDefinition> All { get; } =
    [
        new("model.cold.small", Smoke: true),
        new("model.warm.small", Smoke: true, OperationsPerSample: 64),
        new("model.cold.large-schema-256"),
        new("model.warm.large-schema-256", OperationsPerSample: 32),
        new("query.materialize.sync.dynamic.rows-100.pool-both", Smoke: true),
        new("query.materialize.async.dynamic.rows-100.pool-both", Smoke: true),
        new("query.materialize.sync.compiled.rows-100.pool-both"),
        new("query.materialize.async.compiled.rows-100.pool-both", Smoke: true),
        new("query.materialize.async.compiled.rows-100.pool-none"),
        new("query.materialize.async.compiled.rows-100.pool-context"),
        new("query.materialize.async.compiled.rows-100.pool-connection"),
        new("query.materialize.async.compiled.rows-1.pool-both"),
        new("query.materialize.async.compiled.rows-1000.pool-both"),
        new("resilience.query.async.retry-off.listener-off", Smoke: true),
        new("resilience.query.async.retry-on.listener-off"),
        new("resilience.query.async.retry-off.listener-on"),
        new("resilience.query.async.retry-on.listener-on"),
        new("concurrency.query.async.contexts-1.pool-both", OperationsPerSample: 4),
        new("concurrency.query.async.contexts-4.pool-both", Smoke: true),
        new("concurrency.query.async.contexts-16.pool-both"),
        new("concurrency.query.async.contexts-16.pool-none"),
        new("projection.full.sync.rows-100"),
        new("projection.anonymous.async.rows-100", Smoke: true),
        new("json.compare.element.equal.bytes-1024", OperationsPerSample: 16384),
        new("json.compare.element.equal.bytes-65536", Smoke: true, OperationsPerSample: 4096),
        new("json.compare.element.early-mismatch.bytes-65536", OperationsPerSample: 32768),
        new("json.compare.element.late-mismatch.bytes-65536", OperationsPerSample: 4096),
        new("json.compare.element.equal.bytes-1048576", OperationsPerSample: 256),
        new("json.compare.node.equal.bytes-65536", OperationsPerSample: 32),
        new("json.compare.node.early-mismatch.bytes-65536", OperationsPerSample: 32),
        new("json.compare.node.late-mismatch.bytes-65536", OperationsPerSample: 16),
        new("json.materialize.async.rows-1"),
        new("json.materialize.async.rows-100", Smoke: true),
        new("json.materialize.async.rows-1000"),
        new("json.materialize.sync.rows-100"),
        new("spatial.materialize.async.rows-1"),
        new("spatial.materialize.async.rows-100", Smoke: true),
        new("spatial.materialize.async.rows-1000"),
        new("spatial.materialize.sync.rows-100"),
        new("write.savechanges.sync.rows-10.batch-default"),
        new("write.savechanges.sync.rows-100.batch-default"),
        new("write.savechanges.sync.rows-1000.batch-default"),
        new("write.savechanges.sync.rows-10000.batch-default"),
        new("write.savechanges.async.rows-10.batch-default"),
        new("write.savechanges.async.rows-100.batch-default", Smoke: true),
        new("write.savechanges.async.rows-1000.batch-default"),
        new("write.savechanges.async.rows-10000.batch-default"),
        new("write.savechanges.async.rows-1000.batch-32"),
        new("write.savechanges.async.rows-1000.batch-256"),
        new("translation.corpus.full", Smoke: true, OperationsPerSample: 8),
        new("migration.corpus.full", Smoke: true),
        new("hilo.insert.sync.contexts-1.rows-100"),
        new("hilo.insert.async.contexts-1.rows-100", Smoke: true),
        new("hilo.insert.sync.contexts-10.rows-1000"),
        new("hilo.insert.async.contexts-10.rows-1000"),
    ];
}
