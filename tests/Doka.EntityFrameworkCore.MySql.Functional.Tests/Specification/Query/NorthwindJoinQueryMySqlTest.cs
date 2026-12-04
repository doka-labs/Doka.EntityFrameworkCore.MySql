using Microsoft.EntityFrameworkCore.TestModels.Northwind;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Executes the official relational join contract on the provider.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public class
    NorthwindJoinQueryMySqlTest : NorthwindJoinQueryRelationalTestBase<NorthwindQueryMySqlFixture<NoopModelCustomizer>>
{
    public NorthwindJoinQueryMySqlTest(
        NorthwindQueryMySqlFixture<NoopModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    // These collection shapers retain an outer reference across a derived-table
    // boundary and therefore need LATERAL on MariaDB.

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_with_client_eval_with_collection_shaper(
        bool async
    ) => base.SelectMany_with_client_eval_with_collection_shaper(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_with_selecting_outer_element(
        bool async
    ) => base.SelectMany_with_selecting_outer_element(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task SelectMany_with_selecting_outer_entity_column_and_inner_column(
        bool async
    ) => base.SelectMany_with_selecting_outer_entity_column_and_inner_column(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Take_in_collection_projection_with_FirstOrDefault_on_top_level(
        bool async
    ) => base.Take_in_collection_projection_with_FirstOrDefault_on_top_level(async);

    /// <summary>
    /// Executes byte-collection joins instead of preserving EF Core's upstream
    /// translation-failure expectation.
    /// </summary>
    /// <remarks>
    /// EF Core issue 30677 tracks the skipped upstream test. The provider can
    /// preserve the collection's numeric byte semantics, so this override requires
    /// successful execution. Source:
    /// <see href="https://github.com/dotnet/efcore/issues/30677">dotnet/efcore#30677</see>.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public override async Task Join_local_bytes_closure_is_cached_correctly(
        bool async
    )
    {
        // Act
        byte[] ids =
        [
            1,
            2,
        ];

        // Assert
        await AssertQueryScalar(
            async,
            ss => from employee in ss.Set<Employee>()
                join id in ids on employee.EmployeeID equals id
                select employee.EmployeeID);

        ids = [3];
        await AssertQueryScalar(
            async,
            ss => from employee in ss.Set<Employee>()
                join id in ids on employee.EmployeeID equals id
                select employee.EmployeeID);
    }

    /// <summary>
    /// Executes string-character joins with CLR numeric character semantics instead
    /// of treating digit characters as their decimal values.
    /// </summary>
    /// <remarks>
    /// EF Core issue 30677 tracks the skipped upstream test. The provider accepts
    /// the stronger contract of translating the enumerable string correctly.
    /// Source:
    /// <see href="https://github.com/dotnet/efcore/issues/30677">dotnet/efcore#30677</see>.
    /// </remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public override async Task Join_local_string_closure_is_cached_correctly(
        bool async
    )
    {
        // Act
        var ids = "12";

        // Assert
        await AssertQueryScalar(
            async,
            ss => from employee in ss.Set<Employee>()
                join id in ids on employee.EmployeeID equals id
                select employee.EmployeeID,
            assertEmpty: true);

        // Control characters prove the positive numeric conversion without
        // conflating the character value with decimal text parsing.
        ids = new string([(char)0x0001, (char)0x0002]);
        await AssertQueryScalar(
            async,
            ss => from employee in ss.Set<Employee>()
                join id in ids on employee.EmployeeID equals id
                select employee.EmployeeID);

        ids = "3";
        await AssertQueryScalar(
            async,
            ss => from employee in ss.Set<Employee>()
                join id in ids on employee.EmployeeID equals id
                select employee.EmployeeID,
            assertEmpty: true);
    }

    [Theory]
    [SpecFrameworkLimitationTheory("EFCORE-35028")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task Join_with_key_selectors_being_nested_anonymous_objects(
        bool async
    ) => base.Join_with_key_selectors_being_nested_anonymous_objects(async);

    [Theory]
    [SpecFrameworkLimitationTheory("EFCORE-35028")]
    [InlineData(false)]
    [InlineData(true)]
    public override Task GroupJoin_aggregate_nested_anonymous_key_selectors(
        bool async
    ) => base.GroupJoin_aggregate_nested_anonymous_key_selectors(async);
}
