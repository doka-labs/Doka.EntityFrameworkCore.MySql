namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Interception;

/// <summary>
/// Shared MySQL implementation of the official SaveChanges-interception
/// contract.
/// </summary>
public abstract class SaveChangesInterceptionMySqlTestBase
    : SaveChangesInterceptionTestBase
{
    protected SaveChangesInterceptionMySqlTestBase(
        InterceptionMySqlFixtureBase fixture
    ) : base(fixture) { }

    public abstract class InterceptionMySqlFixtureBase : InterceptionFixtureBase
    {
        protected override string StoreName => "SaveChangesInterception";

        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override IServiceCollection InjectInterceptors(
            IServiceCollection serviceCollection,
            IEnumerable<IInterceptor> injectedInterceptors
        ) => base.InjectInterceptors(
            serviceCollection.AddEntityFrameworkDokaMySql(),
            injectedInterceptors);
    }

    /// <summary>
    /// Exercises SaveChanges interceptors without diagnostic listeners.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class SaveChangesInterceptionMySqlTest
        : SaveChangesInterceptionMySqlTestBase,
            IClassFixture<SaveChangesInterceptionMySqlTest.InterceptionMySqlFixture>
    {
        public SaveChangesInterceptionMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => false;
        }
    }

    /// <summary>
    /// Exercises SaveChanges interceptors with diagnostic listeners.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class SaveChangesInterceptionWithDiagnosticsMySqlTest
        : SaveChangesInterceptionMySqlTestBase,
            IClassFixture<SaveChangesInterceptionWithDiagnosticsMySqlTest.InterceptionMySqlFixture>
    {
        public SaveChangesInterceptionWithDiagnosticsMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => true;
        }
    }
}
