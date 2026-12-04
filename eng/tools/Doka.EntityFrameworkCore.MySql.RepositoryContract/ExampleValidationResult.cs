namespace Doka.EntityFrameworkCore.MySql.RepositoryContract;

internal sealed record ExampleValidationResult(
    int ExampleCount,
    IReadOnlyList<ContractError> Errors
);
