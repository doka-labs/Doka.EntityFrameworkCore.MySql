using Microsoft.EntityFrameworkCore.Query.Translations.Temporal;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official <see cref="DateOnly" /> translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesDateOnlyTranslationsMySqlTest
    : DateOnlyTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesDateOnlyTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
