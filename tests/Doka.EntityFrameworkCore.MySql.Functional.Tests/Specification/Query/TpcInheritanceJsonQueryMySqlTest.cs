namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TpcInheritanceJsonQueryMySqlTest
    : TPCInheritanceJsonQueryRelationalTestBase<TpcInheritanceJsonQueryMySqlFixture>
{
    public TpcInheritanceJsonQueryMySqlTest(
        TpcInheritanceJsonQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
