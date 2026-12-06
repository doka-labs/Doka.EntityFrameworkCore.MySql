namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Interception;

/// <summary>
/// Shared MySQL implementation of the official command-interception
/// contract. Concrete variants exercise injected and diagnostic listeners.
/// </summary>
public abstract class CommandInterceptionMySqlTestBase
    : CommandInterceptionTestBase
{
    protected CommandInterceptionMySqlTestBase(
        InterceptionMySqlFixtureBase fixture
    ) : base(fixture) { }

    public override async Task<string> Intercept_query_passively(
        bool async,
        bool inject
    )
    {
        AssertSql(
            """
            SELECT `s`.`Id`, `s`.`Type` FROM `Singularity` AS `s`
            """,
            await base.Intercept_query_passively(async, inject));

        return null!;
    }

    protected override async Task<string> QueryMutationTest<TInterceptor>(
        bool async,
        bool inject
    )
    {
        AssertSql(
            """
            SELECT `s`.`Id`, `s`.`Type` FROM `Brane` AS `s`
            """,
            await base.QueryMutationTest<TInterceptor>(async, inject));

        return null!;
    }

    public override async Task<string> Intercept_query_to_replace_execution(
        bool async,
        bool inject
    )
    {
        AssertSql(
            """
            SELECT `s`.`Id`, `s`.`Type` FROM `Singularity` AS `s`
            """,
            await base.Intercept_query_to_replace_execution(async, inject));

        return null!;
    }

    public abstract class InterceptionMySqlFixtureBase : InterceptionFixtureBase
    {
        protected override string StoreName => "CommandInterception";

        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override IServiceCollection InjectInterceptors(
            IServiceCollection serviceCollection,
            IEnumerable<IInterceptor> injectedInterceptors
        ) => base.InjectInterceptors(
            serviceCollection.AddEntityFrameworkDokaMySql(),
            injectedInterceptors);
    }

    /// <summary>
    /// Exercises command interceptors without diagnostic-listener
    /// subscriptions.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class CommandInterceptionMySqlTest
        : CommandInterceptionMySqlTestBase,
            IClassFixture<CommandInterceptionMySqlTest.InterceptionMySqlFixture>
    {
        public CommandInterceptionMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => false;
        }
    }

    /// <summary>
    /// Exercises command interceptors with diagnostic-listener subscriptions.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class CommandInterceptionWithDiagnosticsMySqlTest
        : CommandInterceptionMySqlTestBase,
            IClassFixture<CommandInterceptionWithDiagnosticsMySqlTest.InterceptionMySqlFixture>
    {
        public CommandInterceptionWithDiagnosticsMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => true;
        }
    }
}
