namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Executes the official relational navigation-query contract on the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class NorthwindNavigationsQueryMySqlTest : NorthwindNavigationsQueryRelationalTestBase<
    NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindNavigationsQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture
    ) : base(fixture) { }

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Navigation_in_subquery_referencing_outer_query_with_client_side_result_operator_and_count(
        bool async
    ) => base.Navigation_in_subquery_referencing_outer_query_with_client_side_result_operator_and_count(async);
}
