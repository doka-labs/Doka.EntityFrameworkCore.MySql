namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal static class DatabaseCollationMigrationContract
{
    /// <summary>
    /// The required collation used by this migration fixture.
    /// </summary>
    public const string RequiredCollation = "utf8mb4_unicode_ci";

    /// <summary>
    /// The initial collation used by this migration fixture.
    /// </summary>
    public const string InitialCollation = "utf8mb4_bin";

    /// <summary>
    /// The principal table used by this migration fixture.
    /// </summary>
    public const string PrincipalTable = "DokaCollationPrincipals";

    /// <summary>
    /// The dependent table used by this migration fixture.
    /// </summary>
    public const string DependentTable = "DokaCollationDependents";

    /// <summary>
    /// The incompatible table used by this migration fixture.
    /// </summary>
    public const string IncompatibleTable = "DokaCollationIncompatible";

    /// <summary>
    /// The history table used by this migration fixture.
    /// </summary>
    public const string HistoryTable = "__DokaCollationHistory";

    /// <summary>
    /// The incomplete history table used by this migration fixture.
    /// </summary>
    public const string IncompleteHistoryTable = "__DokaIncompleteCollationHistory";

    /// <summary>
    /// The migration id used by this migration fixture.
    /// </summary>
    public const string MigrationId = "20260913000000_DatabaseCollation";

    /// <summary>
    /// The incomplete migration id used by this migration fixture.
    /// </summary>
    public const string IncompleteMigrationId = "20260913000000_IncompleteDatabaseCollation";
}
