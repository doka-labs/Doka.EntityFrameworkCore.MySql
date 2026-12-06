using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class GearsOfWarQueryMySqlTest : GearsOfWarQueryRelationalTestBase<GearsOfWarQueryMySqlFixture>
{
    public GearsOfWarQueryMySqlTest(
        GearsOfWarQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    /// <summary>
    /// Executes the upstream take-then-order contract without assigning a deterministic
    /// relative order to rows whose requested <c>Rank</c> values are equal.
    /// </summary>
    [Theory]
    [InheritedTheoryData]
    public override Task Take_without_orderby_followed_by_orderBy_is_pushed_down1(
        bool async
    ) => VerifyTakeThenOrderByRank(async, cancellationToken: CancellationToken.None);

    /// <summary>
    /// Executes the equivalent query-syntax contract without assigning a deterministic
    /// relative order to rows whose requested <c>Rank</c> values are equal.
    /// </summary>
    [Theory]
    [InheritedTheoryData]
    public override Task Take_without_orderby_followed_by_orderBy_is_pushed_down2(
        bool async
    ) => VerifyTakeThenOrderByRank(async, cancellationToken: CancellationToken.None);

    [Theory]
    [SpecEngineLimitationTheory("MYSQL-MARIADB-TEMPORAL-MICROSECOND-PRECISION", "mysql84", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Non_string_concat_uses_appropriate_type_mapping(
        bool async
    ) => base.Non_string_concat_uses_appropriate_type_mapping(async);

    /// <summary>
    /// Verifies the complete result set and the requested SQL ordering independently.
    /// </summary>
    /// <remarks>
    /// SQL does not define a relative order for equal sort keys. The upstream
    /// LINQ-to-Objects expectation instead retains an earlier ordering because its
    /// sort is stable. The engine references and full rationale are documented on
    /// the equivalent TPC contract.
    /// </remarks>
    /// <param name="cancellationToken">The token observed before invoking the upstream tokenless assertion.</param>
    /// <param name="async">Whether the scenario exercises asynchronous execution.</param>
    private async Task VerifyTakeThenOrderByRank(
        bool async,
        CancellationToken cancellationToken
    )
    {
        // WHY: The upstream EF assertion callback does not expose a cancellation token.
        cancellationToken.ThrowIfCancellationRequested();

        // Act
        // WHY: The upstream harness executes the query and compares its rows in one call.
        await AssertQuery(
            async,
            TakeThenOrderByRankQuery.Create,
            elementSorter: fullName => fullName);

        // Assert
        Assert.Contains("ORDER BY `g0`.`Rank`", Fixture.TestSqlLoggerFactory.Sql, StringComparison.Ordinal);
    }
}
