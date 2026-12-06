namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Modeling;

/// <summary>
/// Validates entity splitting across multiple MySQL tables.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class EntitySplittingMySqlTest : EntitySplittingTestBase
{
    public EntitySplittingMySqlTest(
        NonSharedFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;
}
