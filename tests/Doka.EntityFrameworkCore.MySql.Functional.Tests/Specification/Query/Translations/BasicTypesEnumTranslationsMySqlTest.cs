using Microsoft.EntityFrameworkCore.Query.Translations;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official enum and flags translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesEnumTranslationsMySqlTest
    : EnumTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesEnumTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
