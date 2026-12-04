using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class OptionalDependentQueryMySqlTest : OptionalDependentQueryTestBase<OptionalDependentQueryMySqlFixture>
{
    public OptionalDependentQueryMySqlTest(
        OptionalDependentQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }
}
