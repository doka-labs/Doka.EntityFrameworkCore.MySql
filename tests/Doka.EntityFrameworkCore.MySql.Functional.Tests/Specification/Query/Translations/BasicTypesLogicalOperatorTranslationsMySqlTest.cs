using Microsoft.EntityFrameworkCore.Query.Translations.Operators;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official logical-operator translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesLogicalOperatorTranslationsMySqlTest
    : LogicalOperatorTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesLogicalOperatorTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
