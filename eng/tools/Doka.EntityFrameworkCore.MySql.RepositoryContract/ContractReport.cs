namespace Doka.EntityFrameworkCore.MySql.RepositoryContract;

internal sealed record ContractReport(
    int MarkdownDocumentCount,
    int LocalLinkCount,
    int ExampleCount,
    IReadOnlyList<ContractError> Errors
)
{
    public bool IsValid => Errors.Count == 0;
}
