using NameSpace1;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class AdHocMiscellaneousQueryMySqlTest : AdHocMiscellaneousQueryRelationalTestBase
{
    public AdHocMiscellaneousQueryMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    protected override DbContextOptionsBuilder SetParameterizedCollectionMode(
        DbContextOptionsBuilder optionsBuilder,
        ParameterTranslationMode parameterizedCollectionMode
    )
    {
        new MySqlDbContextOptionsBuilder(optionsBuilder).UseParameterizedCollectionMode(parameterizedCollectionMode);

        return optionsBuilder;
    }

    protected override async Task Seed2951(
        Context2951 context
    )
    {
        await context.Database.ExecuteSqlRawAsync("CREATE TABLE `ZeroKey` (`Id` int NULL)");

        await context.Database.ExecuteSqlRawAsync("INSERT INTO `ZeroKey` (`Id`) VALUES (NULL)");
    }

    public override async Task Multiple_different_entity_type_from_different_namespaces(
        bool async
    )
    {
        var contextFactory = await InitializeAsync<Context23981>();
        await using var context = contextFactory.CreateContext();
        var query = context
            .Set<TestQuery>()
            .FromSqlRaw("SELECT CAST(NULL AS SIGNED) AS `MyValue`");

        _ = async
            ? await query.ToListAsync()
            : query.ToList();
    }

    public override async Task Mapping_JsonElement_property_throws_a_meaningful_exception()
    {
        var contextFactory = await InitializeAsync<Context34752>();
        await using var context = contextFactory.CreateContext();
        using var document = JsonDocument.Parse("""{"enabled":true}""");

        context.Entities.Add(
            new Context34752.Entity
            {
                Json = document.RootElement.Clone(),
            });

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var entity = await context.Entities.SingleAsync();

        Assert.True(
            entity
                .Json
                .GetProperty("enabled")
                .GetBoolean());
    }
}
