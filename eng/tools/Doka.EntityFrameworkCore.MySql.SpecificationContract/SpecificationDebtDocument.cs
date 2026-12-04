namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

/// <summary>
/// Captures every unresolved provider contract for one exact EF Core patch boundary.
/// </summary>
internal sealed record SpecificationDebtDocument(
    int SchemaVersion,
    string EfCoreVersion,
    int InitialProviderGapCount,
    int CurrentProviderGapCount,
    IReadOnlyList<string> CurrentProviderGaps
);
