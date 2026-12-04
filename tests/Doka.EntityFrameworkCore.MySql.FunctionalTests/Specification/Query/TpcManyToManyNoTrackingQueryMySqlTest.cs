namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    TpcManyToManyNoTrackingQueryMySqlTest : TPCManyToManyNoTrackingQueryRelationalTestBase<
    TpcManyToManyQueryMySqlFixture>
{
    public TpcManyToManyNoTrackingQueryMySqlTest(
        TpcManyToManyQueryMySqlFixture fixture
    ) : base(fixture) { }
}
