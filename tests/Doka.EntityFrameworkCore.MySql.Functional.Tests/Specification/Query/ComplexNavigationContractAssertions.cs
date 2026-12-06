using Microsoft.EntityFrameworkCore.TestModels.ComplexNavigationsModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Centralizes the upstream relational contract adaptations shared by both model shapes.
/// </summary>
internal static class ComplexNavigationContractAssertions
{
    private const string QueryTestBaseTypeName = "Microsoft.EntityFrameworkCore.Query.ComplexNavigationsQueryTestBase";

    /// <summary>
    /// Checks the expected upstream client-ordering translation failure.
    /// </summary>
    /// <param name="cancellationToken">The token observed before invoking the upstream tokenless assertion.</param>
    /// <param name="action">The upstream assertion callback to invoke.</param>
    /// <param name="fixtureType">The upstream fixture type named in translation diagnostics.</param>
    public static async Task AssertClientOrderByTranslationFails(
        Func<Task> action,
        Type fixtureType,
        CancellationToken cancellationToken
    )
    {
        // WHY: The upstream EF assertion callback does not expose a cancellation token.
        cancellationToken.ThrowIfCancellationRequested();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(action);
        var queryTestBaseType = $"{QueryTestBaseTypeName}<{fixtureType.FullName}>";
        var expectedDetails = CoreStrings.QueryUnableToTranslateMethod(queryTestBaseType, "ClientMethodNullableInt");

        Assert.Contains(expectedDetails, exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Checks the expected upstream queryable-result validation failure.
    /// </summary>
    /// <param name="cancellationToken">The token observed before invoking the upstream tokenless assertion.</param>
    /// <param name="action">The upstream assertion callback to invoke.</param>
    public static async Task AssertQueryableResultValidationFails(
        Func<Task> action,
        CancellationToken cancellationToken
    )
    {
        // WHY: The upstream EF assertion callback does not expose a cancellation token.
        cancellationToken.ThrowIfCancellationRequested();

        // Materializing IQueryable<T> inside a result projection is invalid. EF Core
        // currently reports that validation failure while creating the query executor.
        await Assert.ThrowsAsync<ArgumentException>(action);
    }

    /// <summary>
    /// Verifies the original custom-projection query, its outer-parent ordering, and
    /// the set of valid first-child results without assuming collection order.
    /// </summary>
    /// <remarks>
    /// The upstream query orders <see cref="Level1" /> rows by their unique ID, but it
    /// does not order the children produced by <c>SelectMany</c>. SQL may therefore
    /// return any child of the first parent. Sources:
    /// <see href="https://dev.mysql.com/doc/refman/8.4/en/limit-optimization.html">
    /// MySQL LIMIT query optimization</see> and
    /// <see href="https://mariadb.com/docs/server/reference/sql-statements/data-manipulation/selecting-data/order-by">
    /// MariaDB ORDER BY</see>.
    /// </remarks>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="async">Whether the scenario exercises asynchronous execution.</param>
    /// <param name="contextFactory">The factory that creates the context used by the query.</param>
    /// <param name="expectedData">The in-memory source of expected query results.</param>
    public static async Task VerifySelectManySubqueryWithCustomProjection(
        bool async,
        Func<DbContext> contextFactory,
        ISetSource expectedData,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        await using var context = contextFactory();
        var query = context
            .Set<Level1>()
            .OrderBy(level1 => level1.Id)
            .SelectMany(level1 => level1.OneToMany_Optional1.Select(level2 => new { level2.Name }))
            .Take(1);

        var firstParent = expectedData
            .Set<Level1>()
            .OrderBy(level1 => level1.Id)
            .First();

        var validNames = firstParent.OneToMany_Optional1.Select(level2 => level2.Name);

        // Act
        var sql = query.ToQueryString();
        var results = async
            ? await query.ToListAsync(cancellationToken: cancellationToken)
            : query.ToList();

        // Assert
        Assert.Contains("ORDER BY `l`.`Id`", sql, StringComparison.Ordinal);

        var result = Assert.Single(results);

        Assert.Contains(result.Name, validNames);
    }
}
