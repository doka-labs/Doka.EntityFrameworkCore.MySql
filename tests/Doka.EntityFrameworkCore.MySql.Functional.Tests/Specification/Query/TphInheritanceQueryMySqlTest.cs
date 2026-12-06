namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TphInheritanceQueryMySqlTest : TPHInheritanceQueryTestBase<TphInheritanceQueryMySqlFixture>
{
    public TphInheritanceQueryMySqlTest(
        TphInheritanceQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
