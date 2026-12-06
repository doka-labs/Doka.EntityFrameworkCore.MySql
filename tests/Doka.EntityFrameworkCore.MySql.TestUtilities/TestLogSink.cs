namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Thread-safe log sink for capturing log entries in tests.
/// </summary>
public sealed class TestLogSink
{
    public ConcurrentQueue<TestLogEntry> Entries { get; } = new();
}
