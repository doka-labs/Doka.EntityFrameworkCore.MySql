namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TpcInheritanceTableSplittingQueryMySqlTest
    : TPCInheritanceTableSplittingQueryRelationalTestBase<TpcInheritanceQueryMySqlFixture>
{
    public TpcInheritanceTableSplittingQueryMySqlTest(
        TpcInheritanceQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
