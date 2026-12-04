namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.CrossCutting.Infrastructure;

/// <summary>
/// Verifies the provider's dependency-injection registrations through the shared fixture.
/// </summary>
[Trait("Category", "Spec")]
public sealed class MySqlProviderServiceRegistrationTest : EntityFrameworkServiceCollectionExtensionsTestBase
{
    public MySqlProviderServiceRegistrationTest() : base(MySqlTestHelpers.Instance) { }
}
