using Microsoft.EntityFrameworkCore.TestModels.Northwind;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

/// <summary>
/// Executes the official relational miscellaneous-query contract on the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class NorthwindMiscellaneousQueryMySqlTest : NorthwindMiscellaneousQueryRelationalTestBase<
    NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindMiscellaneousQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    // These composed subqueries require a correlated derived-table boundary.
    // MariaDB supports neither correlated FROM subqueries nor LATERAL joins.

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Complex_nested_query_doesnt_try_binding_to_grandparent_when_parent_returns_complex_result(
        bool async
    ) => base.Complex_nested_query_doesnt_try_binding_to_grandparent_when_parent_returns_complex_result(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Correlated_collection_with_distinct_without_default_identifiers_projecting_columns(
        bool async
    ) => base.Correlated_collection_with_distinct_without_default_identifiers_projecting_columns(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task
        Correlated_collection_with_distinct_without_default_identifiers_projecting_columns_with_navigation(
            bool async
        ) => base.Correlated_collection_with_distinct_without_default_identifiers_projecting_columns_with_navigation(
        async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task DefaultIfEmpty_Sum_over_collection_navigation(
        bool async
    ) => base.DefaultIfEmpty_Sum_over_collection_navigation(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_correlated_subquery_hard(
        bool async
    ) => base.SelectMany_correlated_subquery_hard(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_correlated_with_Select_value_type_and_DefaultIfEmpty_in_selector(
        bool async
    ) => base.SelectMany_correlated_with_Select_value_type_and_DefaultIfEmpty_in_selector(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_correlated_subquery_ordered(
        bool async
    ) => base.Select_correlated_subquery_ordered(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Select_subquery_recursive_trivial(
        bool async
    ) => base.Select_subquery_recursive_trivial(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Subquery_with_navigation_inside_inline_collection(
        bool async
    ) => base.Subquery_with_navigation_inside_inline_collection(async);

    /// <summary>
    /// Requires a coalesce between an unsigned nullable column and a double
    /// fallback to preserve the promoted CLR result type.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Coalesce_Correct_TypeMapping_Double(
        bool async
    ) => base.Coalesce_Correct_TypeMapping_Double(async);

    /// <summary>
    /// Verifies the projected collection without assigning semantic meaning to
    /// an unordered child sequence.
    /// </summary>
    /// <remarks>
    /// The query orders its parent rows but does not order <c>OrderDetails</c>.
    /// MySQL only guarantees result order for expressions in the applicable
    /// <c>ORDER BY</c>. Source:
    /// <see href="https://dev.mysql.com/doc/refman/8.4/en/select.html">SELECT Statement</see>.
    /// </remarks>
    public override Task Projection_take_collection_projection(
        bool async
    ) => AssertQuery(
        async,
        ss => ss
            .Set<Order>()
            .Where(order => order.OrderID < 10300)
            .OrderBy(order => order.OrderID)
            .Select(order => new
            {
                Item = order,
            })
            .Take(10)
            .Select(element => new
            {
                element.Item.OrderID,
                ProductIds = element
                    .Item
                    .OrderDetails
                    .Select(detail => detail.ProductID)
                    .ToList(),
            }),
        assertOrder: true,
        elementAsserter: (expected,
            actual) =>
        {
            Assert.Equal(expected.OrderID, actual.OrderID);
            AssertCollection(
                expected.ProductIds,
                actual.ProductIds,
                elementSorter: productId => productId,
                elementAsserter: (expectedProductId,
                    actualProductId) => Assert.Equal(expectedProductId, actualProductId));
        });

    /// <summary>
    /// Verifies the paged parent projection while treating its unordered child
    /// collection as an unordered sequence of projected values.
    /// </summary>
    /// <remarks>
    /// MariaDB likewise documents that ordering inside a relational subquery is
    /// not a result-order guarantee. Source:
    /// <see href="https://mariadb.com/kb/en/why-is-order-by-in-a-from-subquery-ignored/">
    /// Why is ORDER BY in a FROM Subquery Ignored?</see>.
    /// </remarks>
    public override Task Projection_skip_take_collection_projection(
        bool async
    ) => AssertQuery(
        async,
        ss => ss
            .Set<Order>()
            .Where(order => order.OrderID < 10300)
            .OrderBy(order => order.OrderID)
            .Select(order => new
            {
                Item = order,
            })
            .Skip(5)
            .Take(10)
            .Select(element => new
            {
                element.Item.OrderID,
                ProductIds = element
                    .Item
                    .OrderDetails
                    .Select(detail => detail.ProductID)
                    .ToList(),
            }),
        assertOrder: true,
        elementAsserter: (expected,
            actual) =>
        {
            Assert.Equal(expected.OrderID, actual.OrderID);
            AssertCollection(
                expected.ProductIds,
                actual.ProductIds,
                elementSorter: productId => productId,
                elementAsserter: (expectedProductId,
                    actualProductId) => Assert.Equal(expectedProductId, actualProductId));
        });

    /// <summary>
    /// Verifies the unbounded paged parent projection without treating its unordered
    /// child collection as an ordered sequence.
    /// </summary>
    public override Task Projection_skip_collection_projection(
        bool async
    ) => AssertQuery(
        async,
        ss => ss
            .Set<Order>()
            .Where(order => order.OrderID < 10300)
            .OrderBy(order => order.OrderID)
            .Select(order => new
            {
                Item = order,
            })
            .Skip(5)
            .Select(element => new
            {
                element.Item.OrderID,
                ProductIds = element
                    .Item
                    .OrderDetails
                    .Select(detail => detail.ProductID)
                    .ToList(),
            }),
        assertOrder: true,
        elementAsserter: (expected,
            actual) =>
        {
            Assert.Equal(expected.OrderID, actual.OrderID);
            AssertCollection(
                expected.ProductIds,
                actual.ProductIds,
                elementSorter: productId => productId,
                elementAsserter: (expectedProductId,
                    actualProductId) => Assert.Equal(expectedProductId, actualProductId));
        });

    /// <summary>
    /// Preserves entity-valued subquery ordering while adding deterministic ordering
    /// for both the selected order and customers without orders.
    /// </summary>
    public override Task Entity_equality_orderby_subquery(
        bool async
    ) => AssertQuery(
        async,
        ss => ss
            .Set<Customer>()
            .OrderBy(customer => customer
                .Orders
                .OrderBy(order => order.OrderID)
                .FirstOrDefault())
            .ThenBy(customer => customer.CustomerID),
        ss => ss
            .Set<Customer>()
            .OrderBy(customer => customer
                .Orders
                .OrderBy(order => order.OrderID)
                .Select(order => (int?)order.OrderID)
                .FirstOrDefault())
            .ThenBy(customer => customer.CustomerID),
        assertOrder: true);

    public override Task Client_code_unknown_method(
        bool async
    ) => AssertTranslationFailed(() => base.Client_code_unknown_method(async));

    public override async Task Client_code_using_instance_in_anonymous_type(
        bool async
    ) => Assert.Equal(
        CoreStrings.ClientProjectionCapturingConstantInTree(typeof(NorthwindMiscellaneousQueryMySqlTest).FullName!),
        (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            base.Client_code_using_instance_in_anonymous_type(async))).Message);

    public override async Task Client_code_using_instance_in_static_method(
        bool async
    ) => Assert.Equal(
        CoreStrings.ClientProjectionCapturingConstantInMethodArgument(
            typeof(NorthwindMiscellaneousQueryMySqlTest).FullName!,
            "StaticMethod"),
        (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            base.Client_code_using_instance_in_static_method(async))).Message);

    public override async Task Client_code_using_instance_method_throws(
        bool async
    ) => Assert.Equal(
        CoreStrings.ClientProjectionCapturingConstantInMethodInstance(
            typeof(NorthwindMiscellaneousQueryMySqlTest).FullName!,
            "InstanceMethod"),
        (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            base.Client_code_using_instance_method_throws(async))).Message);

    public override async Task Entity_equality_through_subquery_composite_key(
        bool async
    ) => Assert.Equal(
        CoreStrings.EntityEqualityOnCompositeKeyEntitySubqueryNotSupported("==", nameof(OrderDetail)),
        (await Assert.ThrowsAsync<InvalidOperationException>(() =>
            base.Entity_equality_through_subquery_composite_key(async))).Message);

    public override async Task Max_on_empty_sequence_throws(
        bool async
    ) => await Assert.ThrowsAsync<InvalidOperationException>(() => base.Max_on_empty_sequence_throws(async));

    public override Task
        Select_DTO_constructor_distinct_with_collection_projection_translated_to_server_with_binding_after_client_eval(
            bool async
        ) => base
        .Select_DTO_constructor_distinct_with_collection_projection_translated_to_server_with_binding_after_client_eval(
            async);
}
