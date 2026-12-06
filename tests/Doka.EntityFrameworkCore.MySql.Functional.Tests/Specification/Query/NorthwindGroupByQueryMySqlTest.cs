namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Executes the official relational grouping contract on the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class
    NorthwindGroupByQueryMySqlTest : NorthwindGroupByQueryRelationalTestBase<
    NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindGroupByQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture) { }

    // These grouping projections require per-outer-row derived-table evaluation,
    // which MariaDB cannot express without a LATERAL join.

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task AsEnumerable_in_subquery_for_GroupBy(
        bool async
    ) => base.AsEnumerable_in_subquery_for_GroupBy(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Complex_query_with_groupBy_in_subquery1(
        bool async
    ) => base.Complex_query_with_groupBy_in_subquery1(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Complex_query_with_groupBy_in_subquery2(
        bool async
    ) => base.Complex_query_with_groupBy_in_subquery2(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Complex_query_with_groupBy_in_subquery3(
        bool async
    ) => base.Complex_query_with_groupBy_in_subquery3(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Complex_query_with_groupBy_in_subquery4(
        bool async
    ) => base.Complex_query_with_groupBy_in_subquery4(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task GroupBy_Count_in_projection(
        bool async
    ) => base.GroupBy_Count_in_projection(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_nested_collection_with_groupby(
        bool async
    ) => base.Select_nested_collection_with_groupby(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_uncorrelated_collection_with_groupby_multiple_collections_work(
        bool async
    ) => base.Select_uncorrelated_collection_with_groupby_multiple_collections_work(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_uncorrelated_collection_with_groupby_when_outer_is_distinct(
        bool async
    ) => base.Select_uncorrelated_collection_with_groupby_when_outer_is_distinct(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_uncorrelated_collection_with_groupby_works(
        bool async
    ) => base.Select_uncorrelated_collection_with_groupby_works(async);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task GroupBy_aggregate_left_join_GroupBy_aggregate_left_join(
        bool async
    ) => base.GroupBy_aggregate_left_join_GroupBy_aggregate_left_join(async);

    // EF Core still produces incorrect grouping semantics for these shapes before
    // provider SQL generation can reconstruct the lost query intent.

    [SpecFrameworkLimitationTheory("EFCORE-29014")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task GroupBy_with_group_key_being_navigation_with_complex_projection(
        bool async
    ) => base.GroupBy_with_group_key_being_navigation_with_complex_projection(async);

    [SpecFrameworkLimitationTheory("EFCORE-27130")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task GroupBy_aggregate_from_multiple_query_in_same_projection(
        bool async
    ) => base.GroupBy_aggregate_from_multiple_query_in_same_projection(async);

    [SpecFrameworkLimitationTheory("EFCORE-27130")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task GroupBy_aggregate_from_multiple_query_in_same_projection_3(
        bool async
    ) => base.GroupBy_aggregate_from_multiple_query_in_same_projection_3(async);
}
