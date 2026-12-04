namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TphInheritanceJsonQueryMySqlTest
    : TPHInheritanceJsonQueryRelationalTestBase<TphInheritanceJsonQueryMySqlFixture>
{
    public TphInheritanceJsonQueryMySqlTest(
        TphInheritanceJsonQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
