namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record TrxContractReport(
    int Total,
    int Passed,
    int NotExecuted,
    int Failed,
    IReadOnlyList<string> Errors
)
{
    internal bool IsValid => Errors.Count == 0;
}
