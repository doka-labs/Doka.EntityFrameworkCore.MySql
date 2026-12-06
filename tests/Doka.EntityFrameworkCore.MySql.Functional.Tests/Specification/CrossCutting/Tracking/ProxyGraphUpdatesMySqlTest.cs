namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Tracking;

/// <summary>
/// Runs graph updates with change-tracking and lazy-loading proxies enabled together.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class ProxyGraphUpdatesMySqlTest : ProxyGraphUpdatesTestBase<ProxyGraphUpdatesMySqlTest.MySqlFixture>
{
    public ProxyGraphUpdatesMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    protected override bool DoesLazyLoading => true;

    protected override bool DoesChangeTracking => true;

    protected override void UseTransaction(
        DatabaseFacade facade,
        IDbContextTransaction transaction
    ) => facade.UseTransaction(transaction.GetDbTransaction());

    public sealed class MySqlFixture : ProxyGraphUpdatesFixtureBase
    {
        protected override string StoreName => "ProxyGraphChangeTrackingAndLazyLoadingUpdatesTest";

        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public override DbContextOptionsBuilder AddOptions(
            DbContextOptionsBuilder builder
        ) => base.AddOptions(
            builder
                .UseChangeTrackingProxies()
                .UseLazyLoadingProxies());

        protected override IServiceCollection AddServices(
            IServiceCollection serviceCollection
        ) => base.AddServices(serviceCollection.AddEntityFrameworkProxies());
    }
}
