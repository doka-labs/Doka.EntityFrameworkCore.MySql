namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class AdHocAdvancedMappingsQueryMySqlTest : AdHocAdvancedMappingsQueryRelationalTestBase
{
    public AdHocAdvancedMappingsQueryMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;

    public override async Task Query_generates_correct_datetime2_parameter_definition(
        int? fractionalSeconds,
        string postfix
    )
    {
        if (fractionalSeconds == 7)
        {
            await AssertInvalidTemporalPrecision(()
                => base.Query_generates_correct_datetime2_parameter_definition(fractionalSeconds, postfix));

            return;
        }

        await base.Query_generates_correct_datetime2_parameter_definition(fractionalSeconds, postfix);
    }

    public override async Task Query_generates_correct_timespan_parameter_definition(
        int? fractionalSeconds,
        string postfix
    )
    {
        if (fractionalSeconds == 7)
        {
            await AssertInvalidTemporalPrecision(()
                => base.Query_generates_correct_timespan_parameter_definition(fractionalSeconds, postfix));

            return;
        }

        await base.Query_generates_correct_timespan_parameter_definition(fractionalSeconds, postfix);
    }

    private static async Task AssertInvalidTemporalPrecision(
        Func<Task> action
    )
    {
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(action);

        Assert.Equal("precision", exception.ParamName);
        Assert.Equal(7, exception.ActualValue);
    }
}
