namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record SpecificationContractReport(
    string EfCoreVersion,
    int InitialProviderGapCount,
    int CurrentProviderGapCount,
    IReadOnlyList<string> CurrentProviderGaps,
    IReadOnlyList<string> Errors
)
{
    internal bool IsValid => Errors.Count == 0;
}
