namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    TpcManyToManyQueryMySqlTest : TPCManyToManyQueryRelationalTestBase<TpcManyToManyQueryMySqlFixture>
{
    public TpcManyToManyQueryMySqlTest(
        TpcManyToManyQueryMySqlFixture fixture
    ) : base(fixture) { }
}
