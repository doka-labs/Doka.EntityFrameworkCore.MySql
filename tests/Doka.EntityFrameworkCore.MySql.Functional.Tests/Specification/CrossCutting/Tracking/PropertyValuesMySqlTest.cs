namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Tracking;

/// <summary>
/// Runs current, original, and database property-value semantics against MySQL.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class PropertyValuesMySqlTest : PropertyValuesRelationalTestBase<PropertyValuesMySqlTest.MySqlFixture>
{
    public PropertyValuesMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : PropertyValuesRelationalFixture
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
