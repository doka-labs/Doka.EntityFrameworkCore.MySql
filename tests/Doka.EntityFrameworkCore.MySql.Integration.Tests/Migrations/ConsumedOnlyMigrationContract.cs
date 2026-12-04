namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal static class ConsumedOnlyMigrationContract
{
    /// <summary>
    /// The history table used by this migration fixture.
    /// </summary>
    public const string HistoryTable = "__DokaConsumedOnlyMigrationHistory";

    /// <summary>
    /// The migration id used by this migration fixture.
    /// </summary>
    public const string MigrationId = "20260909000000_ConsumedOnlyMigration";
}
