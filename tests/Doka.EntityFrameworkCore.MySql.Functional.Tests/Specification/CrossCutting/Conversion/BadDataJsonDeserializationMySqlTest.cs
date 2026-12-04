namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Conversion;

/// <summary>
/// Verifies that malformed JSON is rejected during provider materialization.
/// </summary>
/// <remarks>
/// The upstream contract creates throwaway contexts with a replacement model-cache-key
/// service. Those intentionally distinct test option graphs use transient providers, and
/// their expected isolation diagnostic must not make the result depend on suite order.
/// </remarks>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class BadDataJsonDeserializationMySqlTest : BadDataJsonDeserializationTestBase
{
    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder
    ) => base.OnConfiguring(
        MySqlTestHelpers.Instance.UseProviderOptions(optionsBuilder.UseTransientInternalServiceProvider()));
}
