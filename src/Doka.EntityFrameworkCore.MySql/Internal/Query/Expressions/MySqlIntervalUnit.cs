namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Closed set of interval units accepted by provider-internal date/time sentinels.
/// </summary>
internal enum MySqlIntervalUnit
{
    Year,
    Month,
    Day,
    Hour,
    Minute,
    Second,
}
