using Microsoft.EntityFrameworkCore.Query.Translations;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Translations;

/// <summary>
/// Executes the official byte-array translation contract against the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BasicTypesByteArrayTranslationsMySqlTest
    : ByteArrayTranslationsTestBase<BasicTypesQueryMySqlFixture>
{
    public BasicTypesByteArrayTranslationsMySqlTest(
        BasicTypesQueryMySqlFixture fixture
    ) : base(fixture) { }
}
