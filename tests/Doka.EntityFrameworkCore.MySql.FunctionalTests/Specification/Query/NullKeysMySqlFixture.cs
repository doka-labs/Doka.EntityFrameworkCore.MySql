namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class NullKeysMySqlFixture : NullKeysTestBase<NullKeysMySqlFixture>.NullKeysFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
