namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Interception;

/// <summary>
/// Verifies query-expression interceptors registered through dependency injection.
/// </summary>
public abstract class QueryExpressionInterceptionMySqlTestBase : QueryExpressionInterceptionTestBase
{
    protected QueryExpressionInterceptionMySqlTestBase(
        InterceptionMySqlFixtureBase fixture
    ) : base(fixture) { }

    public abstract class InterceptionMySqlFixtureBase : InterceptionFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public override DbContextOptionsBuilder AddOptions(
            DbContextOptionsBuilder builder
        ) => base.AddOptions(

            // The isolation contract requires one provider per interceptor graph.
            // The shared option policy keeps that provider transient and makes
            // the expected isolation diagnostic independent of suite order.
            builder.UseTransientInternalServiceProvider());

        protected override IServiceCollection InjectInterceptors(
            IServiceCollection serviceCollection,
            IEnumerable<IInterceptor> injectedInterceptors
        ) => base.InjectInterceptors(serviceCollection.AddEntityFrameworkDokaMySql(), injectedInterceptors);
    }
}
