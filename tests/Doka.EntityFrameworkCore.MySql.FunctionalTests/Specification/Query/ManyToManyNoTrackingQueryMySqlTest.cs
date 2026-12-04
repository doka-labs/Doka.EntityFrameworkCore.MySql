using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    ManyToManyNoTrackingQueryMySqlTest : ManyToManyNoTrackingQueryRelationalTestBase<ManyToManyQueryMySqlFixture>
{
    public ManyToManyNoTrackingQueryMySqlTest(
        ManyToManyQueryMySqlFixture fixture
    ) : base(fixture) { }
}
