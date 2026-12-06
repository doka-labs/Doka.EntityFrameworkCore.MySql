using Microsoft.EntityFrameworkCore.Query.Translations.Operators;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official arithmetic-operator translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesArithmeticOperatorTranslationsMySqlTest
    : ArithmeticOperatorTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesArithmeticOperatorTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
