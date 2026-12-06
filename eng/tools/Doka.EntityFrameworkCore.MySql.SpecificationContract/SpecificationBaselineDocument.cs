namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record SpecificationBaselineDocument(
    int SchemaVersion,
    IReadOnlyList<string> EfCoreVersions,
    IReadOnlyList<string> SupportedTargets,
    string PublicationGate,
    int InitialProviderGapCount,
    string AssignmentFingerprint,
    IReadOnlyList<SpecificationBaselineEntry> Entries
);
