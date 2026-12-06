namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Infrastructure;

/// <summary>
/// Applies EF Core's public API consistency rules to the provider assembly.
/// </summary>
[Trait("Category", "Spec")]
public sealed class MySqlApiConsistencyTest : ApiConsistencyTestBase<MySqlApiConsistencyTest.MySqlFixture>
{
    public MySqlApiConsistencyTest(
        MySqlFixture fixture
    ) : base(fixture) { }

    protected override Assembly TargetAssembly => typeof(MySqlDbContextOptionsBuilder).Assembly;

    protected override void AddServices(
        ServiceCollection serviceCollection
    ) => serviceCollection.AddEntityFrameworkDokaMySql();

    public sealed class MySqlFixture : ApiConsistencyFixtureBase
    {
        public override HashSet<Type> FluentApiTypes { get; } =
        [
            typeof(MySqlDbContextOptionsBuilderExtensions),
            typeof(MySqlEntityTypeBuilderExtensions),
            typeof(MySqlIndexBuilderExtensions),
            typeof(MySqlModelBuilderExtensions),
            typeof(MySqlPropertyBuilderExtensions),
            typeof(MySqlServiceCollectionExtensions),
        ];
    }
}
