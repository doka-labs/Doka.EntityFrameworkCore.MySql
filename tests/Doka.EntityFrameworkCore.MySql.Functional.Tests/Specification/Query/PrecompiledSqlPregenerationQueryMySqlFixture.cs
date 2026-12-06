namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class PrecompiledSqlPregenerationQueryMySqlFixture : PrecompiledSqlPregenerationQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    public override PrecompiledQueryTestHelpers PrecompiledQueryTestHelpers
        => MySqlPrecompiledQueryTestHelpers.Instance;
}
