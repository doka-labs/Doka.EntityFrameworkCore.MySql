namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal static class IndexKeyMigrationContract
{
    /// <summary>
    /// The overlong migration used by this migration fixture.
    /// </summary>
    public const string OverlongMigration = "20260831000000_OverlongIndex";

    /// <summary>
    /// The boundary migration used by this migration fixture.
    /// </summary>
    public const string BoundaryMigration = "20260831000100_BoundaryIndex";

    /// <summary>
    /// The overlong history table used by this migration fixture.
    /// </summary>
    public const string OverlongHistoryTable = "__DokaOverlongIndexHistory";

    /// <summary>
    /// The boundary history table used by this migration fixture.
    /// </summary>
    public const string BoundaryHistoryTable = "__DokaBoundaryIndexHistory";

    /// <summary>
    /// The evolution history table used by this migration fixture.
    /// </summary>
    public const string EvolutionHistoryTable = "__DokaIndexEvolutionHistory";

    /// <summary>
    /// The overlong table used by this migration fixture.
    /// </summary>
    public const string OverlongTable = "DokaOverlongIndexProbe";

    /// <summary>
    /// The boundary table used by this migration fixture.
    /// </summary>
    public const string BoundaryTable = "DokaBoundaryIndexProbe";

    /// <summary>
    /// The evolution table used by this migration fixture.
    /// </summary>
    public const string EvolutionTable = "DokaIndexEvolutionProbe";

    /// <summary>
    /// The overlong index used by this migration fixture.
    /// </summary>
    public const string OverlongIndex = "IX_DokaOverlongIndexProbe_Value";

    /// <summary>
    /// The boundary index used by this migration fixture.
    /// </summary>
    public const string BoundaryIndex = "IX_DokaBoundaryIndexProbe_Value";

    /// <summary>
    /// The evolution index used by this migration fixture.
    /// </summary>
    public const string EvolutionIndex = "IX_DokaIndexEvolutionProbe_TenantId_Code";
}
