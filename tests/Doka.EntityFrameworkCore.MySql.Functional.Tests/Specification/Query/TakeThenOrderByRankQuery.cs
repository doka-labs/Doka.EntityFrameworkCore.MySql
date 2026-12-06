using Microsoft.EntityFrameworkCore.TestModels.GearsOfWarModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Provides the shared query shape for inheritance strategies that verify take
/// pushdown followed by replacement ordering.
/// </summary>
internal static class TakeThenOrderByRankQuery
{
    /// <summary>
    /// Builds the query shared by the inheritance conformance contracts.
    /// </summary>
    public static IQueryable<string> Create(
        ISetSource source
    ) => source
        .Set<Gear>()
        .Where(gear => !gear.HasSoulPatch)
        .Take(999)
        .OrderBy(gear => gear.FullName)

        // The second OrderBy intentionally replaces the preceding ordering. ThenBy
        // would retain FullName as the primary key and change this conformance contract.
        // ReSharper disable once MultipleOrderBy
        .OrderBy(gear => gear.Rank)
        .Select(gear => gear.FullName);
}
