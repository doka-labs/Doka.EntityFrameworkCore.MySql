namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class PrecompiledSqlPregenerationQueryMySqlFixture : PrecompiledSqlPregenerationQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override PrecompiledQueryTestHelpers PrecompiledQueryTestHelpers
        => MySqlPrecompiledQueryTestHelpers.Instance;
}
