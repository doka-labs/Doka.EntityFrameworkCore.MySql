namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query.Fixtures;

public sealed class ComplexTypeQueryMySqlFixture : ComplexTypeQueryRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
