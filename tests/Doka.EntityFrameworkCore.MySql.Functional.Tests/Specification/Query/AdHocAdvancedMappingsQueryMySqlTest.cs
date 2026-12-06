namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class AdHocAdvancedMappingsQueryMySqlTest : AdHocAdvancedMappingsQueryRelationalTestBase
{
    public AdHocAdvancedMappingsQueryMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    [DirectTheory]
    [InlineData(null, "")]
    [InlineData(1, " (Scale = 1)")]
    [InlineData(2, " (Scale = 2)")]
    [InlineData(3, " (Scale = 3)")]
    [InlineData(4, " (Scale = 4)")]
    [InlineData(5, " (Scale = 5)")]
    [InlineData(6, " (Scale = 6)")]
    public override Task Query_generates_correct_datetime2_parameter_definition(
        int? fractionalSeconds,
        string postfix
    ) => base.Query_generates_correct_datetime2_parameter_definition(fractionalSeconds, postfix);

    [DirectTheory]
    [InlineData(null, "")]
    [InlineData(1, " (Scale = 1)")]
    [InlineData(2, " (Scale = 2)")]
    [InlineData(3, " (Scale = 3)")]
    [InlineData(4, " (Scale = 4)")]
    [InlineData(5, " (Scale = 5)")]
    [InlineData(6, " (Scale = 6)")]
    public override Task Query_generates_correct_timespan_parameter_definition(
        int? fractionalSeconds,
        string postfix
    ) => base.Query_generates_correct_timespan_parameter_definition(fractionalSeconds, postfix);

    [SpecEngineLimitationFact("MYSQL-MARIADB-TEMPORAL-MICROSECOND-PRECISION", "mysql84", "mariadb114", "mariadb118")]
    public Task Query_generates_correct_datetime2_parameter_definition_at_precision_7()
        => base.Query_generates_correct_datetime2_parameter_definition(7, " (Scale = 7)");

    [SpecEngineLimitationFact("MYSQL-MARIADB-TEMPORAL-MICROSECOND-PRECISION", "mysql84", "mariadb114", "mariadb118")]
    public Task Query_generates_correct_timespan_parameter_definition_at_precision_7()
        => base.Query_generates_correct_timespan_parameter_definition(7, " (Scale = 7)");
}
