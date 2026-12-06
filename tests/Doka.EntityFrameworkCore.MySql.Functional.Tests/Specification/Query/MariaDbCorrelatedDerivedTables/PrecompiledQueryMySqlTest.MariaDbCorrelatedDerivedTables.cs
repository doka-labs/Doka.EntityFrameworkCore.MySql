namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed partial class PrecompiledQueryMySqlTest
{
    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task ValuesExpression() => base.ValuesExpression();
}
