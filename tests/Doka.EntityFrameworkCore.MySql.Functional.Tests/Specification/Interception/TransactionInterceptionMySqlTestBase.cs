namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Interception;

/// <summary>
/// Shared MySQL implementation of the official transaction-interception
/// contract.
/// </summary>
public abstract class TransactionInterceptionMySqlTestBase
    : TransactionInterceptionTestBase
{
    protected TransactionInterceptionMySqlTestBase(
        InterceptionMySqlFixtureBase fixture
    ) : base(fixture) { }

    public abstract class InterceptionMySqlFixtureBase : InterceptionFixtureBase
    {
        protected override string StoreName => "TransactionInterception";

        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override IServiceCollection InjectInterceptors(
            IServiceCollection serviceCollection,
            IEnumerable<IInterceptor> injectedInterceptors
        ) => base.InjectInterceptors(
            serviceCollection.AddEntityFrameworkDokaMySql(),
            injectedInterceptors);
    }

    /// <summary>
    /// Exercises transaction interceptors without diagnostic listeners.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class TransactionInterceptionMySqlTest
        : TransactionInterceptionMySqlTestBase,
            IClassFixture<TransactionInterceptionMySqlTest.InterceptionMySqlFixture>
    {
        public TransactionInterceptionMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => false;
        }
    }

    /// <summary>
    /// Exercises transaction interceptors with diagnostic listeners.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class TransactionInterceptionWithDiagnosticsMySqlTest
        : TransactionInterceptionMySqlTestBase,
            IClassFixture<TransactionInterceptionWithDiagnosticsMySqlTest.InterceptionMySqlFixture>
    {
        public TransactionInterceptionWithDiagnosticsMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => true;
        }
    }
}
