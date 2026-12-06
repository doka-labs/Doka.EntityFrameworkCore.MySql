using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Runs primitive-collection translation and materialization through MySQL JSON storage.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class PrimitiveCollectionsQueryMySqlTest
    : PrimitiveCollectionsQueryRelationalTestBase<PrimitiveCollectionsQueryMySqlFixture>
{
    public PrimitiveCollectionsQueryMySqlTest(
        PrimitiveCollectionsQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    /// <summary>
    /// Verifies that an empty primitive collection remains a valid JSON array in storage.
    /// </summary>
    [Fact]
    public async Task Empty_collection_is_persisted_as_json_array()
    {
        // Arrange
        await using var context = Fixture
            .GetContextCreator()();

        var storedValue = await context
            .Database
            .SqlQueryRaw<string>(
                """
                SELECT HEX(`Ints`) AS `Value`
                FROM `PrimitiveCollectionsEntity`
                WHERE `Id` = 5
                """)
            .SingleAsync();

        Assert.Equal("5B5D", storedValue);
    }
}
