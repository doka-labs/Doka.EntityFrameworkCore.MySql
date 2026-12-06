using Microsoft.EntityFrameworkCore.Query.Translations.Operators;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the remaining official operator translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesMiscellaneousOperatorTranslationsMySqlTest
    : MiscellaneousOperatorTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesMiscellaneousOperatorTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
