using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    ManyToManyNoTrackingQueryMySqlTest : ManyToManyNoTrackingQueryRelationalTestBase<ManyToManyQueryMySqlFixture>
{
    public ManyToManyNoTrackingQueryMySqlTest(
        ManyToManyQueryMySqlFixture fixture
    ) : base(fixture) { }
}
