using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    ComplexNavigationsSharedTypeQueryMySqlTest : ComplexNavigationsSharedTypeQueryRelationalTestBase<
    ComplexNavigationsSharedTypeMySqlFixture>
{
    public ComplexNavigationsSharedTypeQueryMySqlTest(
        ComplexNavigationsSharedTypeMySqlFixture fixture
    ) : base(fixture) { }

    /// <summary>
    /// Verifies the ordered-parent projection without assigning an order to the
    /// selected parent's child collection.
    /// </summary>
    [Theory]
    [InheritedTheoryData]
    public override Task SelectMany_subquery_with_custom_projection(
        bool async
    ) => ComplexNavigationContractAssertions.VerifySelectManySubqueryWithCustomProjection(
        async,
        Fixture.CreateContext,
        Fixture.GetExpectedData(),
        cancellationToken: CancellationToken.None);

    public override async Task GroupJoin_client_method_in_OrderBy(
        bool async
    )
    {
        await ComplexNavigationContractAssertions.AssertClientOrderByTranslationFails(
            () => base.GroupJoin_client_method_in_OrderBy(async),
            typeof(ComplexNavigationsSharedTypeMySqlFixture),
            cancellationToken: CancellationToken.None);
    }

    public override async Task Join_with_result_selector_returning_queryable_throws_validation_error(
        bool async
    )
    {
        await ComplexNavigationContractAssertions.AssertQueryableResultValidationFails(
            () => base.Join_with_result_selector_returning_queryable_throws_validation_error(async),
            cancellationToken: CancellationToken.None);
    }
}
