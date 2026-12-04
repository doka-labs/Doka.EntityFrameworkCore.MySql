namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class TpcRelationshipsQueryMySqlFixture : TPCRelationshipsQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
