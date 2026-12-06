namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record DiscoveryTargetExpectation(
    string Target,
    IReadOnlyList<string> FixtureTypes,
    int MinimumTestCount,
    string TestIdsSha256,
    IReadOnlyList<string> TestIds
);
