namespace Doka.EntityFrameworkCore.MySql.RepositoryContract;

internal sealed record ContractError(
    string RelativePath,
    int? Line,
    string Message
)
{
    public override string ToString() => Line is null
        ? $"{RelativePath}: {Message}"
        : $"{RelativePath}:{Line}: {Message}";
}
