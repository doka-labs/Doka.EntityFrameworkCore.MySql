namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class PrecompiledQueryMySqlFixture : PrecompiledQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override PrecompiledQueryTestHelpers PrecompiledQueryTestHelpers
        => MySqlPrecompiledQueryTestHelpers.Instance;
}
