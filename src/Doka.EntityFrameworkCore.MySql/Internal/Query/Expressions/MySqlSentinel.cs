namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Parsed sentinel identity, including the interval unit required by date/time
/// addition sentinels.
/// </summary>
internal readonly record struct MySqlSentinel(
    MySqlSentinelKind Kind,
    MySqlIntervalUnit? IntervalUnit = null
);
