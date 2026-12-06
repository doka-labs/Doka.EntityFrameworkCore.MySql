using Microsoft.Extensions.Logging;

namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Logger implementation that enqueues all log entries into a <see cref="TestLogSink" />.
/// </summary>
public sealed class TestLogger : ILogger
{
    private readonly string _categoryName;
    private readonly TestLogSink _sink;

    public TestLogger(
        string categoryName,
        TestLogSink sink
    )
    {
        _categoryName = categoryName;
        _sink = sink;
    }

    public IDisposable BeginScope<TState>(
        TState state
    )
        where TState : notnull => NullScope.Instance;

    public bool IsEnabled(
        LogLevel logLevel
    ) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    )
    {
        var structuredState = new Dictionary<string, object?>(StringComparer.Ordinal);

        if (state is IEnumerable<KeyValuePair<string, object?>> values)
        {
            foreach (var pair in values)
            {
                structuredState[pair.Key] = pair.Value;
            }
        }

        var activity = Activity.Current;

        _sink.Entries.Enqueue(
            new TestLogEntry(
                _categoryName,
                logLevel,
                eventId,
                formatter(state, exception),
                structuredState,
                activity?.TraceId.ToString(),
                activity?.SpanId.ToString(),
                exception?.GetType()));
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
