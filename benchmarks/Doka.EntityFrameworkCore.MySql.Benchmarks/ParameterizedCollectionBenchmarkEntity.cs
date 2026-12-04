namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

/// <summary>
/// Represents one indexed row used to compare parameterized GUID collection
/// strategies at production-scale cardinalities.
/// </summary>
public sealed class ParameterizedCollectionBenchmarkEntity
{
    /// <summary>Gets or sets the deterministic row identifier.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the GUID stored in the native binary format.</summary>
    public Guid BinaryId { get; set; }

    /// <summary>Gets or sets the GUID stored in the interoperable character format.</summary>
    public Guid CharId { get; set; }
}
