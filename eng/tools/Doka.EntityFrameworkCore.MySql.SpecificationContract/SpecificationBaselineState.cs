namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record SpecificationBaselineState(
    int CurrentProviderGapCount,
    IReadOnlyList<string> CurrentProviderGaps
);
