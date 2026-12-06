using Microsoft.Extensions.Logging;

namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Immutable record representing a captured log entry.
/// </summary>
public sealed record TestLogEntry(
    string Category,
    LogLevel LogLevel,
    EventId EventId,
    string Message,
    IReadOnlyDictionary<string, object?> State,
    string? TraceId,
    string? SpanId,
    Type? ExceptionType
);
