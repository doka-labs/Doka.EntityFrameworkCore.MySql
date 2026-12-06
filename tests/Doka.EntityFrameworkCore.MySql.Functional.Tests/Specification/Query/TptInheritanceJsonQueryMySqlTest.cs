namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TptInheritanceJsonQueryMySqlTest
    : TPTInheritanceJsonQueryRelationalTestBase<TptInheritanceJsonQueryMySqlFixture>
{
    public TptInheritanceJsonQueryMySqlTest(
        TptInheritanceJsonQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
