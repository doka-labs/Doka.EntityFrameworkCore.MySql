using Microsoft.EntityFrameworkCore.Query.Translations.Temporal;
using Microsoft.EntityFrameworkCore.TestModels.BasicTypesModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official <see cref="TimeSpan" /> translation contract against the provider.
/// </summary>
/// <remarks>
/// MySQL and MariaDB preserve at most six fractional-second digits, so stored values
/// have no independently representable nanosecond component. Sources:
/// <see href="https://dev.mysql.com/doc/refman/8.4/en/fractional-seconds.html">
/// MySQL fractional seconds</see> and
/// <see href="https://mariadb.com/docs/server/reference/sql-functions/date-time-functions/microseconds-in-mariadb">
/// MariaDB microseconds</see>.
/// </remarks>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesTimeSpanTranslationsMySqlTest
    : TimeSpanTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesTimeSpanTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }

    /// <summary>
    /// Verifies that engine-stored <see cref="TimeSpan" /> values expose zero
    /// nanoseconds beyond their preserved microsecond component.
    /// </summary>
    public override Task Nanoseconds() => AssertQuery(source => source
        .Set<BasicTypesEntity>()
        .Where(entity => entity.TimeSpan.Nanoseconds == 0));

    /// <summary>
    /// Verifies that adding two stored-duration expressions executes through
    /// the provider's ADDTIME translation and preserves materialized values.
    /// </summary>
    [Fact]
    public async Task Addition_translates_to_addtime_and_preserves_results()
    {
        // Act
        Fixture.TestSqlLoggerFactory.Clear();

        // Assert
        await AssertQuery(source => source
            .Set<BasicTypesEntity>()
            .Select(entity => entity.TimeSpan + TimeSpan.FromMinutes(1)));

        Assert.Contains("ADDTIME(", Fixture.TestSqlLoggerFactory.Sql, StringComparison.Ordinal);
    }
}
