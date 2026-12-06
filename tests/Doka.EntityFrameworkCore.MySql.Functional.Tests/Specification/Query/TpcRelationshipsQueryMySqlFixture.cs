namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class TpcRelationshipsQueryMySqlFixture : TPCRelationshipsQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
