namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class NullKeysMySqlFixture : NullKeysTestBase<NullKeysMySqlFixture>.NullKeysFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
