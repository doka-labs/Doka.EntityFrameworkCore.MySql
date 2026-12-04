namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Executes the official relational projection contract on the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class
    NorthwindSelectQueryMySqlTest : NorthwindSelectQueryRelationalTestBase<
    NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindSelectQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    // These projections need per-outer-row composition after pagination,
    // set operations, or nested shaping and therefore require LATERAL.

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Collection_projection_selecting_outer_element_followed_by_take(
        bool async
    ) => base.Collection_projection_selecting_outer_element_followed_by_take(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task
        Project_single_element_from_collection_with_OrderBy_Distinct_and_FirstOrDefault_followed_by_projecting_length(
            bool async
        ) => base
        .Project_single_element_from_collection_with_OrderBy_Distinct_and_FirstOrDefault_followed_by_projecting_length(
            async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Reverse_in_SelectMany_with_Take(
        bool async
    ) => base.Reverse_in_SelectMany_with_Take(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Reverse_in_projection_subquery_single_result(
        bool async
    ) => base.Reverse_in_projection_subquery_single_result(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_correlated_with_outer_2(
        bool async
    ) => base.SelectMany_correlated_with_outer_2(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_correlated_with_outer_4(
        bool async
    ) => base.SelectMany_correlated_with_outer_4(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_correlated_with_outer_6(
        bool async
    ) => base.SelectMany_correlated_with_outer_6(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_correlated_with_outer_7(
        bool async
    ) => base.SelectMany_correlated_with_outer_7(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_nested_collection_deep(
        bool async
    ) => base.Select_nested_collection_deep(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_nested_collection_deep_distinct_no_identifiers(
        bool async
    ) => base.Select_nested_collection_deep_distinct_no_identifiers(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Set_operation_in_pending_collection(
        bool async
    ) => base.Set_operation_in_pending_collection(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Take_on_correlated_collection_in_first(
        bool async
    ) => base.Take_on_correlated_collection_in_first(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Take_on_top_level_and_on_collection_projection_with_outer_apply(
        bool async
    ) => base.Take_on_top_level_and_on_collection_projection_with_outer_apply(async);

    public override async Task
        Correlated_collection_after_distinct_with_complex_projection_not_containing_original_identifier(
            bool async
        ) => Assert.Equal(
        RelationalStrings.InsufficientInformationToIdentifyElementOfCollectionJoin,
        (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            base.Correlated_collection_after_distinct_with_complex_projection_not_containing_original_identifier(
                async))).Message);

    public override Task Member_binding_after_ctor_arguments_fails_with_client_eval(
        bool async
    ) => AssertTranslationFailed(() => base.Member_binding_after_ctor_arguments_fails_with_client_eval(async));

    /// <summary>
    /// Preserves EF Core's specific unmapped-property translation contract instead
    /// of reducing every translation failure to the generic query message.
    /// </summary>
    public override async Task
        SelectMany_with_collection_being_correlated_subquery_which_references_non_mapped_properties_from_inner_and_outer_entity(
            bool async
        ) => await AssertUnableToTranslateEFProperty(() =>
        base
            .SelectMany_with_collection_being_correlated_subquery_which_references_non_mapped_properties_from_inner_and_outer_entity(
                async));
}
