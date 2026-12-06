namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Loading;

/// <summary>
/// Exercises field-only navigation loading and relationship fixup.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class FieldsOnlyLoadMySqlTest : FieldsOnlyLoadTestBase<FieldsOnlyLoadMySqlTest.MySqlFixture>
{
    public FieldsOnlyLoadMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : FieldsOnlyLoadFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
