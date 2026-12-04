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

    protected override DbContextOptionsBuilder SetParameterizedCollectionMode(
        DbContextOptionsBuilder optionsBuilder,
        ParameterTranslationMode parameterizedCollectionMode
    )
    {
        new MySqlDbContextOptionsBuilder(optionsBuilder).UseParameterizedCollectionMode(parameterizedCollectionMode);

        return optionsBuilder;
    }

    [Fact]
    public override Task Parameter_with_inferred_value_converter() => base.Parameter_with_inferred_value_converter();

    [Fact]
    public override async Task Column_collection_of_strings_Contains()
    {
        // Act
        // WHY: The upstream specification executes the query and compares its rows in one call.
        await base.Column_collection_of_strings_Contains();

        var sql = Fixture.TestSqlLoggerFactory.Sql;

        // Assert
        if (MySqlTestStore.ServerVersion.Profile.Engine.Has(EngineCapability.JsonContainsComparesDecodedStrings))
        {
            Assert.Contains("JSON_CONTAINS(`p`.`Strings`", sql, StringComparison.Ordinal);
            Assert.DoesNotContain("JSON_TABLE(`p`.`Strings`", sql, StringComparison.Ordinal);
        }
        else
        {
            // WHY: MDEV-39995 requires decoded member comparisons on affected MariaDB
            // versions; direct JSON_CONTAINS would restore the escaped-string defect.
            Assert.DoesNotContain("JSON_CONTAINS(", sql, StringComparison.Ordinal);
            Assert.Contains("CASE WHEN `p`.`Strings` IS NULL THEN NULL ELSE (", sql, StringComparison.Ordinal);
            Assert.Contains(
                "JSON_TABLE(`p`.`Strings`, '$[*]' COLUMNS (`value` JSON PATH '$'))",
                sql,
                StringComparison.Ordinal);

            Assert.Contains("JSON_TYPE(`s`.`value`) = 'NULL'", sql, StringComparison.Ordinal);
            Assert.Contains("JSON_TYPE(`s`.`value`) = 'STRING'", sql, StringComparison.Ordinal);
            Assert.Contains("CAST(JSON_UNQUOTE(`s`.`value`) AS BINARY) = CAST(", sql, StringComparison.Ordinal);
            Assert.Contains("LIMIT 1", sql, StringComparison.Ordinal);
            Assert.Contains(") IS NOT NULL END)", sql, StringComparison.Ordinal);
        }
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

        var storedInts = await context
            .Database
            .SqlQueryRaw<string>(
                """
                SELECT HEX(`Ints`) AS `Value`
                FROM `PrimitiveCollectionsEntity`
                WHERE `Id` = 5
                """)
            .SingleAsync(Xunit.TestContext.Current.CancellationToken);

        var storedStrings = await context
            .Database
            .SqlQueryRaw<string>(
                """
                SELECT HEX(`Strings`) AS `Value`
                FROM `PrimitiveCollectionsEntity`
                WHERE `Id` = 5
                """)
            .SingleAsync(Xunit.TestContext.Current.CancellationToken);

        // Act
        var invalidStringCollectionIds = await context
            .Database
            .SqlQueryRaw<string>(
                """
                SELECT COALESCE(GROUP_CONCAT(`Id` ORDER BY `Id`), '') AS `Value`
                FROM `PrimitiveCollectionsEntity`
                WHERE JSON_VALID(`Strings`) = 0
                """)
            .SingleAsync(Xunit.TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("5B5D", storedInts);
        Assert.Equal("5B5D", storedStrings);
        Assert.Equal(string.Empty, invalidStringCollectionIds);
    }
}
