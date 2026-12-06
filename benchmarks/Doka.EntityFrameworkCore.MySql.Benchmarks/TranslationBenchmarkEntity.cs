namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

public sealed class TranslationBenchmarkEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public double Score { get; set; }

    public int SignedValue { get; set; }

    public int ShiftCount { get; set; }

    public Guid Token { get; set; }

    public byte[] BinaryPayload { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public TimeSpan Duration { get; set; }
}
