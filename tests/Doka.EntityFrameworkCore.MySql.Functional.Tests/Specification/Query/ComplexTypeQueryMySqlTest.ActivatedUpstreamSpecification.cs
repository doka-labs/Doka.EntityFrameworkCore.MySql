namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Runs the complex-type pushdown contract on MySQL and records MariaDB's existing
/// correlated-derived-table engine boundary.
/// </summary>
public sealed partial class ComplexTypeQueryMySqlTest
{
    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Same_complex_type_projected_twice_with_pushdown_as_part_of_another_projection(
        bool async
    ) => base.Same_complex_type_projected_twice_with_pushdown_as_part_of_another_projection(async);
}
