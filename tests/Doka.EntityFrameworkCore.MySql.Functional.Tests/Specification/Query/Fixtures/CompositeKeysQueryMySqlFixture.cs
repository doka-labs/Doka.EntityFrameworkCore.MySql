namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

public sealed class CompositeKeysQueryMySqlFixture : CompositeKeysQueryRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
