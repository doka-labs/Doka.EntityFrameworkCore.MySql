namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TphInheritanceTableSplittingQueryMySqlTest
    : TPHInheritanceTableSplittingQueryRelationalTestBase<TphInheritanceQueryMySqlFixture>
{
    public TphInheritanceTableSplittingQueryMySqlTest(
        TphInheritanceQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
