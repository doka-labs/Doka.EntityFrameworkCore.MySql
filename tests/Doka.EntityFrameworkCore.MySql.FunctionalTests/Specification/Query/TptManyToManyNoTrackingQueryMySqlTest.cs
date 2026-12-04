namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    TptManyToManyNoTrackingQueryMySqlTest : TPTManyToManyNoTrackingQueryRelationalTestBase<
    TptManyToManyQueryMySqlFixture>
{
    public TptManyToManyNoTrackingQueryMySqlTest(
        TptManyToManyQueryMySqlFixture fixture
    ) : base(fixture) { }
}
