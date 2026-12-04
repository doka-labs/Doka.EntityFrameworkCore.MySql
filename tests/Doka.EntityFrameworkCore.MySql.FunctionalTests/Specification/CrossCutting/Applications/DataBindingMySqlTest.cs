using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.CrossCutting.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.CrossCutting.Applications;

/// <summary>
/// Verifies application data binding against the shared relational Formula 1 model.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class DataBindingMySqlTest : DataBindingTestBase<MySqlF1Fixture>
{
    public DataBindingMySqlTest(
        MySqlF1Fixture fixture
    ) : base(fixture) { }
}
