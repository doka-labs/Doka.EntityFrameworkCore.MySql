namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class IncludeOneToOneMySqlTest : IncludeOneToOneTestBase<IncludeOneToOneMySqlFixture>
{
    public IncludeOneToOneMySqlTest(
        IncludeOneToOneMySqlFixture fixture
    ) : base(fixture) { }
}
