namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

public sealed class CompositeKeysQueryMySqlFixture : CompositeKeysQueryRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
