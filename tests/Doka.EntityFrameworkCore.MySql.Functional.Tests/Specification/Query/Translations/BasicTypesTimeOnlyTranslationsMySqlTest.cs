using Microsoft.EntityFrameworkCore.Query.Translations.Temporal;
using Microsoft.EntityFrameworkCore.TestModels.BasicTypesModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official <see cref="TimeOnly" /> translation contract against the provider.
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
public sealed class BasicTypesTimeOnlyTranslationsMySqlTest
    : TimeOnlyTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesTimeOnlyTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }

    /// <summary>
    /// Verifies that engine-stored <see cref="TimeOnly" /> values expose zero
    /// nanoseconds beyond their preserved microsecond component.
    /// </summary>
    public override Task Nanosecond() => AssertQuery(source => source
        .Set<BasicTypesEntity>()
        .Where(entity => entity.TimeOnly.Nanosecond == 0));
}
