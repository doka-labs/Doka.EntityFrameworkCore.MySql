namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal static class TimestampRepairMigrationContract
{
    /// <summary>
    /// The history table used by this migration fixture.
    /// </summary>
    public const string HistoryTable = "__DokaTimestampRepairHistory";

    /// <summary>
    /// The initial migration used by this migration fixture.
    /// </summary>
    public const string InitialMigration = "20260821000000_TimestampRepairInitial";

    /// <summary>
    /// The invalid migration used by this migration fixture.
    /// </summary>
    public const string InvalidMigration = "20260821000100_TimestampRepairInvalid";

    /// <summary>
    /// The table used by this migration fixture.
    /// </summary>
    public const string Table = "DokaTimestampRepairProbe";
}
