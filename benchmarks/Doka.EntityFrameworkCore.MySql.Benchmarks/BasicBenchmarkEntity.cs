namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed class BasicBenchmarkEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string Payload { get; set; } = string.Empty;
}
