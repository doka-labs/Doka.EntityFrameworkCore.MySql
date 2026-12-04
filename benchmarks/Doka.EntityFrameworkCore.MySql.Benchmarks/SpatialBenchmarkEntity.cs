namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed class SpatialBenchmarkEntity
{
    public int Id { get; set; }

    public Point Location { get; set; } = default!;
}
