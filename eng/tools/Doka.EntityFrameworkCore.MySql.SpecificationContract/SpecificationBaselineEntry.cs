namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record SpecificationBaselineEntry(
    string UpstreamBaseId,
    IReadOnlyList<string> EfCoreVersions,
    string SuiteDomain,
    string BaselineState,
    IReadOnlyList<string> ProviderTypes,
    int? ClosurePhase,
    string OwnerSurface,
    IReadOnlyList<string> Targets,
    string Evidence,
    string ExpiresAt,
    string? ClosureEvidence
);
