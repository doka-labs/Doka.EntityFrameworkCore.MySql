namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class CacheRecordingLogger : ILogger<MySqlDistributedCache>
{
    public List<Entry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(
        TState state
    )
        where TState : notnull => null;

    public bool IsEnabled(
        LogLevel logLevel
    ) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) => Entries.Add(new Entry(logLevel, eventId, formatter(state, exception), exception));

    internal readonly record struct Entry(
        LogLevel Level,
        EventId EventId,
        string Message,
        Exception? Exception
    );
}
