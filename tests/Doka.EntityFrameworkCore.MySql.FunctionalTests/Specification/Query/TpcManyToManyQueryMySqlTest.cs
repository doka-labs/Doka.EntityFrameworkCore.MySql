namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    TpcManyToManyQueryMySqlTest : TPCManyToManyQueryRelationalTestBase<TpcManyToManyQueryMySqlFixture>
{
    public TpcManyToManyQueryMySqlTest(
        TpcManyToManyQueryMySqlFixture fixture
    ) : base(fixture) { }
}
