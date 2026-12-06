namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed record PerformanceWorkload(
    string Id,
    Func<CancellationToken, ValueTask<long>> ExecuteAsync,
    Func<CancellationToken, ValueTask>? PrepareAsync = null,
    Func<CancellationToken, ValueTask>? CleanupAsync = null
);
