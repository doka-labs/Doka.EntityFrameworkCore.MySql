using Microsoft.EntityFrameworkCore.Query.Translations.Temporal;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official <see cref="DateTimeOffset" /> translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesDateTimeOffsetTranslationsMySqlTest
    : DateTimeOffsetTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesDateTimeOffsetTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
