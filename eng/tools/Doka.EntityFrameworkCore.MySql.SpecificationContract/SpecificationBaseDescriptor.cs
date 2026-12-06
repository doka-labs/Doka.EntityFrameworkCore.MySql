namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

internal sealed record SpecificationBaseDescriptor(
    string Id,
    string Assembly,
    string Type,
    string? BaseTypeId,
    bool IsAbstract,
    int GenericArity,
    string SuiteDomain,
    IReadOnlyList<string> FixtureContracts,
    IReadOnlyList<int> DeclaredTestIndexes,
    IReadOnlyList<int> InheritedTestIndexes
);
