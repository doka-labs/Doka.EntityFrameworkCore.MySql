namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class IncludeOneToOneMySqlTest : IncludeOneToOneTestBase<IncludeOneToOneMySqlFixture>
{
    public IncludeOneToOneMySqlTest(
        IncludeOneToOneMySqlFixture fixture
    ) : base(fixture) { }
}
