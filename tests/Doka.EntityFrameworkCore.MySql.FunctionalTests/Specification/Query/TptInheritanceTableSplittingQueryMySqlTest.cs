namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TptInheritanceTableSplittingQueryMySqlTest
    : TPTInheritanceTableSplittingQueryRelationalTestBase<TptInheritanceQueryMySqlFixture>
{
    public TptInheritanceTableSplittingQueryMySqlTest(
        TptInheritanceQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
