namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed partial class ComplexNavigationsSharedTypeQueryMySqlTest
{
    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Contains_with_subquery_optional_navigation_and_constant_item(
        bool async
    ) => base.Contains_with_subquery_optional_navigation_and_constant_item(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Correlated_projection_with_first(
        bool async
    ) => base.Correlated_projection_with_first(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Let_let_contains_from_outer_let(
        bool async
    ) => base.Let_let_contains_from_outer_let(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Multiple_select_many_in_projection(
        bool async
    ) => base.Multiple_select_many_in_projection(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Nested_SelectMany_correlated_with_join_table_correctly_translated_to_apply(
        bool async
    ) => base.Nested_SelectMany_correlated_with_join_table_correctly_translated_to_apply(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Single_select_many_in_projection_with_take(
        bool async
    ) => base.Single_select_many_in_projection_with_take(async);
}
