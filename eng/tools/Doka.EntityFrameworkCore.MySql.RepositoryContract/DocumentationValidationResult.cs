namespace Doka.EntityFrameworkCore.MySql.RepositoryContract;

internal sealed record DocumentationValidationResult(
    int DocumentCount,
    int LinkCount,
    IReadOnlyList<ContractError> Errors
);
