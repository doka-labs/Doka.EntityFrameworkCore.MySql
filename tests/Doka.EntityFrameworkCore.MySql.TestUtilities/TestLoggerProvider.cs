using Microsoft.Extensions.Logging;

namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Logger provider that routes all log output to a <see cref="TestLogSink" />.
/// </summary>
public sealed class TestLoggerProvider : ILoggerProvider
{
    private readonly TestLogSink _sink;

    public TestLoggerProvider(
        TestLogSink sink
    )
    {
        _sink = sink;
    }

    public ILogger CreateLogger(
        string categoryName
    ) => new TestLogger(categoryName, _sink);

    public void Dispose() { }
}
