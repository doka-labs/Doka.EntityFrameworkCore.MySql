namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>
/// Materialized two-column projection used by projection benchmarks and workload
/// evidence. A concrete type prevents a terminal aggregate from replacing row
/// materialization.
/// </summary>
public sealed class BenchmarkProjection
{
    /// <summary>Gets the projected entity identifier.</summary>
    public int Id { get; init; }

    /// <summary>Gets the projected entity name.</summary>
    public string Name { get; init; } = string.Empty;
}
