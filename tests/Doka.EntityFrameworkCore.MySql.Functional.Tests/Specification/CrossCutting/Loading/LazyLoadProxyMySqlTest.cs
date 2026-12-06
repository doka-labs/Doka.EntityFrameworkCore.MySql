namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Loading;

/// <summary>
/// Exercises lazy-loading proxies through the relational provider pipeline.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class LazyLoadProxyMySqlTest : LazyLoadProxyRelationalTestBase<LazyLoadProxyMySqlTest.MySqlFixture>
{
    public LazyLoadProxyMySqlTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    public sealed class MySqlFixture : LoadRelationalFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

        public override DbContextOptionsBuilder AddOptions(
            DbContextOptionsBuilder builder
        ) => base.AddOptions(builder.UseLazyLoadingProxies());
    }
}
