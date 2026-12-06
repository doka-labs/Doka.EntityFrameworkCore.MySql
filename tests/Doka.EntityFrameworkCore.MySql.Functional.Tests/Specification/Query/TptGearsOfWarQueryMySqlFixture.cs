namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class TptGearsOfWarQueryMySqlFixture : TPTGearsOfWarQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
