namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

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
