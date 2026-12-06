namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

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
