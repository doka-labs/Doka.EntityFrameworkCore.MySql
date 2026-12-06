namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record DiscoveryContractDocument(
    int SchemaVersion,
    string EfCoreVersion,
    string ProviderAssembly,
    IReadOnlyList<DiscoveryTargetExpectation> Targets
);
