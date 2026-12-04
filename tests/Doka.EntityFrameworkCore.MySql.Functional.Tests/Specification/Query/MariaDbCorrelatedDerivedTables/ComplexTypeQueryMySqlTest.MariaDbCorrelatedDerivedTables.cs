namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed partial class ComplexTypeQueryMySqlTest
{
    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Same_entity_with_complex_type_projected_twice_with_pushdown_as_part_of_another_projection(
        bool async
    ) => base.Same_entity_with_complex_type_projected_twice_with_pushdown_as_part_of_another_projection(async);
}
