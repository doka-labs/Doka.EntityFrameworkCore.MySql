using Microsoft.EntityFrameworkCore.TestModels.ConcurrencyModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Verifies ExecuteSql and SqlQuery command execution, including stored procedures.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class SqlExecutorMySqlTest : SqlExecutorTestBase<NorthwindQueryMySqlFixture<SqlExecutorModelCustomizer>>
{
    public SqlExecutorMySqlTest(
        NorthwindQueryMySqlFixture<SqlExecutorModelCustomizer> fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture)
    {
        Fixture.TestSqlLoggerFactory.Clear();
        Fixture.TestSqlLoggerFactory.SetTestOutputHelper(testOutputHelper);
    }

    protected override string TenMostExpensiveProductsSproc => "CALL `Ten Most Expensive Products`();";

    protected override string CustomerOrderHistorySproc => "CALL `CustOrderHist`(@CustomerID);";

    protected override string CustomerOrderHistoryWithGeneratedParameterSproc => "CALL `CustOrderHist`({0});";

    protected override DbParameter CreateDbParameter(
        string name,
        object value
    ) => new MySqlParameter
    {
        ParameterName = name,
        Value = value,
    };

    public override async Task Executes_stored_procedure(
        bool async
    )
    {
        await using var context = CreateContext();

        Assert.Equal(
            0,
            async
                ? await context.Database.ExecuteSqlRawAsync(TenMostExpensiveProductsSproc)

                // WHY: The synchronous branch of this case exercises the synchronous API.
                // ReSharper disable once MethodHasAsyncOverload
                : context.Database.ExecuteSqlRaw(TenMostExpensiveProductsSproc));
    }

    public override async Task Executes_stored_procedure_with_parameter(
        bool async
    )
    {
        await using var context = CreateContext();
        var parameter = CreateDbParameter("@CustomerID", "ALFKI");

        Assert.Equal(
            0,
            async
                ? await context.Database.ExecuteSqlRawAsync(CustomerOrderHistorySproc, parameter)

                // WHY: The synchronous branch of this case exercises the synchronous API.
                // ReSharper disable once MethodHasAsyncOverload
                : context.Database.ExecuteSqlRaw(CustomerOrderHistorySproc, parameter));
    }

    public override async Task Executes_stored_procedure_with_generated_parameter(
        bool async
    )
    {
        await using var context = CreateContext();

        Assert.Equal(
            0,
            async
                ? await context.Database.ExecuteSqlRawAsync(CustomerOrderHistoryWithGeneratedParameterSproc, "ALFKI")

                // WHY: The synchronous branch of this case exercises the synchronous API.
                // ReSharper disable once MethodHasAsyncOverload
                : context.Database.ExecuteSqlRaw(CustomerOrderHistoryWithGeneratedParameterSproc, "ALFKI"));
    }

    public override async Task Query_with_parameters(
        bool async
    )
    {
        var city = "London";
        var contactTitle = "Sales Representative";

        await using var context = CreateContext();

        var actual = async
            ? await context.Database.ExecuteSqlRawAsync(
                "SELECT COUNT(*) FROM `Customers` " + "WHERE `City` = {0} AND `ContactTitle` = {1}",
                city,
                contactTitle)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlRaw(
                "SELECT COUNT(*) FROM `Customers` " + "WHERE `City` = {0} AND `ContactTitle` = {1}",
                city,
                contactTitle);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_dbParameter_with_name(
        bool async
    )
    {
        var city = CreateDbParameter("@city", "London");

        await using var context = CreateContext();

        var actual = async
            ? await context.Database.ExecuteSqlRawAsync("SELECT COUNT(*) FROM `Customers` WHERE `City` = @city", city)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlRaw("SELECT COUNT(*) FROM `Customers` WHERE `City` = @city", city);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_positional_dbParameter_with_name(
        bool async
    )
    {
        var city = CreateDbParameter("@city", "London");

        await using var context = CreateContext();

        var actual = async
            ? await context.Database.ExecuteSqlRawAsync("SELECT COUNT(*) FROM `Customers` WHERE `City` = {0}", city)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlRaw("SELECT COUNT(*) FROM `Customers` WHERE `City` = {0}", city);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_positional_dbParameter_without_name(
        bool async
    )
    {
        var city = CreateDbParameter(name: null!, value: "London");

        await using var context = CreateContext();

        var actual = async
            ? await context.Database.ExecuteSqlRawAsync("SELECT COUNT(*) FROM `Customers` WHERE `City` = {0}", city)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlRaw("SELECT COUNT(*) FROM `Customers` WHERE `City` = {0}", city);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_dbParameters_mixed(
        bool async
    )
    {
        var city = "London";
        var contactTitle = "Sales Representative";
        var cityParameter = CreateDbParameter("@city", city);
        var contactTitleParameter = CreateDbParameter("@contactTitle", contactTitle);

        await using var context = CreateContext();

        var actual = async
            ? await context.Database.ExecuteSqlRawAsync(
                "SELECT COUNT(*) FROM `Customers` " + "WHERE `City` = {0} AND `ContactTitle` = @contactTitle",
                city,
                contactTitleParameter)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlRaw(
                "SELECT COUNT(*) FROM `Customers` " + "WHERE `City` = {0} AND `ContactTitle` = @contactTitle",
                city,
                contactTitleParameter);

        Assert.Equal(-1, actual);

        actual = async
            ? await context.Database.ExecuteSqlRawAsync(
                "SELECT COUNT(*) FROM `Customers` " + "WHERE `City` = @city AND `ContactTitle` = {1}",
                cityParameter,
                contactTitle)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlRaw(
                "SELECT COUNT(*) FROM `Customers` " + "WHERE `City` = @city AND `ContactTitle` = {1}",
                cityParameter,
                contactTitle);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_parameters_interpolated(
        bool async
    )
    {
        var city = "London";
        var contactTitle = "Sales Representative";

        await using var context = CreateContext();
        FormattableString command = $"""
            SELECT COUNT(*) FROM `Customers`
            WHERE `City` = {city} AND `ContactTitle` = {contactTitle}
            """;

        var actual = async
            ? await context.Database.ExecuteSqlInterpolatedAsync(command)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlInterpolated(command);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_DbParameters_interpolated(
        bool async
    )
    {
        var city = CreateDbParameter("city", "London");
        var contactTitle = CreateDbParameter("contactTitle", "Sales Representative");

        await using var context = CreateContext();
        FormattableString command = $"""
            SELECT COUNT(*) FROM `Customers`
            WHERE `City` = {city} AND `ContactTitle` = {contactTitle}
            """;

        var actual = async
            ? await context.Database.ExecuteSqlInterpolatedAsync(command)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSqlInterpolated(command);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_parameters_interpolated_2(
        bool async
    )
    {
        var city = "London";
        var contactTitle = "Sales Representative";

        await using var context = CreateContext();
        FormattableString command = $"""
            SELECT COUNT(*) FROM `Customers`
            WHERE `City` = {city} AND `ContactTitle` = {contactTitle}
            """;

        var actual = async
            ? await context.Database.ExecuteSqlAsync(command)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSql(command);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_DbParameters_interpolated_2(
        bool async
    )
    {
        var city = CreateDbParameter("city", "London");
        var contactTitle = CreateDbParameter("contactTitle", "Sales Representative");

        await using var context = CreateContext();
        FormattableString command = $"""
            SELECT COUNT(*) FROM `Customers`
            WHERE `City` = {city} AND `ContactTitle` = {contactTitle}
            """;

        var actual = async
            ? await context.Database.ExecuteSqlAsync(command)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSql(command);

        Assert.Equal(-1, actual);
    }

    public override async Task Query_with_parameters_custom_converter(
        bool async
    )
    {
        var city = new City
        {
            Name = "London",
        };

        var contactTitle = "Sales Representative";

        await using var context = CreateContext();
        FormattableString command = $"""
            SELECT COUNT(*) FROM `Customers`
            WHERE `City` = {city} AND `ContactTitle` = {contactTitle}
            """;

        var actual = async
            ? await context.Database.ExecuteSqlAsync(command)

            // WHY: The synchronous branch of this case exercises the synchronous API.
            // ReSharper disable once MethodHasAsyncOverload
            : context.Database.ExecuteSql(command);

        Assert.Equal(-1, actual);
    }
}
