namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Modeling;

/// <summary>
/// Verifies that the provider's service-registration surface satisfies EF Core's
/// relational dependency-injection contract.
/// </summary>
[Trait("Category", "Spec")]
public sealed class MySqlServiceCollectionExtensionsTest : RelationalServiceCollectionExtensionsTestBase
{
    public MySqlServiceCollectionExtensionsTest() : base(MySqlTestHelpers.Instance) { }
}
