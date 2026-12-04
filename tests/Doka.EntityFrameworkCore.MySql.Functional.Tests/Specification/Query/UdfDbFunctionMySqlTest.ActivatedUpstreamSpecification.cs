namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Records the rowset-function boundary for the remaining upstream-skipped UDF
/// contract instead of inheriting an untracked framework skip.
/// </summary>
public sealed partial class UdfDbFunctionMySqlTest
{
    [Fact]
    [SpecEngineLimitationFact("MYSQL-MARIADB-SCALAR-STORED-FUNCTIONS", "mysql84", "mariadb114", "mariadb118")]
    public override void QF_Select_Direct_In_Anonymous_distinct() => base.QF_Select_Direct_In_Anonymous_distinct();
}
