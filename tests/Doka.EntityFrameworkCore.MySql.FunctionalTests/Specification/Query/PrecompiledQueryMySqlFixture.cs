namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class PrecompiledQueryMySqlFixture : PrecompiledQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override PrecompiledQueryTestHelpers PrecompiledQueryTestHelpers
        => MySqlPrecompiledQueryTestHelpers.Instance;
}
