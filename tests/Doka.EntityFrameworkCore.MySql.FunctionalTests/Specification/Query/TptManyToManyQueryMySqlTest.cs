namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    TptManyToManyQueryMySqlTest : TPTManyToManyQueryRelationalTestBase<TptManyToManyQueryMySqlFixture>
{
    public TptManyToManyQueryMySqlTest(
        TptManyToManyQueryMySqlFixture fixture
    ) : base(fixture) { }
}
