namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Interception;

/// <summary>
/// Shared MySQL implementation of the official connection-interception
/// contract, including connection creation, replacement, failure, and
/// disposal paths.
/// </summary>
/// <remarks>
/// The upstream contract adds per-test interceptor instances to throwaway
/// context options. Both provider-configuration paths use transient providers,
/// and their expected isolation diagnostic must not make results depend on the
/// process-wide provider count established by earlier tests.
/// </remarks>
public abstract class ConnectionInterceptionMySqlTestBase
    : ConnectionInterceptionTestBase
{
    private static readonly MySqlServerVersion s_serverVersion =
        MySqlServerVersion.MySql(new Version(8, 4, 0));

    protected ConnectionInterceptionMySqlTestBase(
        InterceptionMySqlFixtureBase fixture
    ) : base(fixture) { }

    protected override DbContextOptionsBuilder ConfigureProvider(
        DbContextOptionsBuilder optionsBuilder
    ) => optionsBuilder
        .UseTransientInternalServiceProvider()
        .UseMySql(
            "Server=localhost;Database=DokaConnectionInterception;User ID=root;",
            s_serverVersion);

    protected override BadUniverseContext CreateBadUniverse(
        DbContextOptionsBuilder optionsBuilder
    ) => new(
        optionsBuilder
            .UseTransientInternalServiceProvider()
            .UseMySql(new ThrowingDbConnection(), s_serverVersion)
            .Options);

    public abstract class InterceptionMySqlFixtureBase : InterceptionFixtureBase
    {
        protected override string StoreName => "ConnectionInterception";

        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        protected override IServiceCollection InjectInterceptors(
            IServiceCollection serviceCollection,
            IEnumerable<IInterceptor> injectedInterceptors
        ) => base.InjectInterceptors(
            serviceCollection.AddEntityFrameworkDokaMySql(),
            injectedInterceptors);
    }

    private sealed class ThrowingDbConnection : DbConnection
    {
        [AllowNull]
        public override string ConnectionString { get; set; } =
            "Server=localhost;GuidFormat=Binary16;";

        public override string Database => "Database";

        public override string DataSource => "DataSource";

        public override string ServerVersion => throw new NotImplementedException();

        public override ConnectionState State => ConnectionState.Closed;

        public override void ChangeDatabase(
            string databaseName
        ) => throw new NotImplementedException();

        public override void Close() => throw new NotImplementedException();

        public override void Open() => throw new NotImplementedException();

        protected override DbTransaction BeginDbTransaction(
            IsolationLevel isolationLevel
        ) => throw new NotImplementedException();

        protected override DbCommand CreateDbCommand() => throw new NotImplementedException();
    }

    /// <summary>
    /// Exercises connection interceptors without diagnostic-listener
    /// subscriptions.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class ConnectionInterceptionMySqlTest
        : ConnectionInterceptionMySqlTestBase,
            IClassFixture<ConnectionInterceptionMySqlTest.InterceptionMySqlFixture>
    {
        public ConnectionInterceptionMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => false;
        }
    }

    /// <summary>
    /// Exercises connection interceptors with diagnostic-listener
    /// subscriptions.
    /// </summary>
    [Trait("Category", "Spec")]
    [Collection(FunctionalDatabaseTestGroup.Name)]
    public sealed class ConnectionInterceptionWithDiagnosticsMySqlTest
        : ConnectionInterceptionMySqlTestBase,
            IClassFixture<ConnectionInterceptionWithDiagnosticsMySqlTest.InterceptionMySqlFixture>
    {
        public ConnectionInterceptionWithDiagnosticsMySqlTest(
            InterceptionMySqlFixture fixture
        ) : base(fixture) { }

        public sealed class InterceptionMySqlFixture : InterceptionMySqlFixtureBase
        {
            protected override bool ShouldSubscribeToDiagnosticListener => true;
        }
    }
}
