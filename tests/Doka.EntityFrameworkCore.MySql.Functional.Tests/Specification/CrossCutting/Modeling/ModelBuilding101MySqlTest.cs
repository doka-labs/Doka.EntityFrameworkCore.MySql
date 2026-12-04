namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Modeling;

/// <summary>
/// Exercises the provider-independent model-building examples through MySQL options.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ModelBuilding101MySqlTest : ModelBuilding101RelationalTestBase
{
    protected override DbContextOptionsBuilder ConfigureContext(
        DbContextOptionsBuilder optionsBuilder
    ) => MySqlTestHelpers.Instance.UseProviderOptions(optionsBuilder);
}
