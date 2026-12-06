using Microsoft.EntityFrameworkCore.Query.Translations.Operators;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official comparison-operator translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesComparisonOperatorTranslationsMySqlTest
    : ComparisonOperatorTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesComparisonOperatorTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
