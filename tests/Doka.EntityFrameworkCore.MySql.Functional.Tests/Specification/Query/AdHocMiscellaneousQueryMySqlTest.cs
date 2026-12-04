using NameSpace1;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class AdHocMiscellaneousQueryMySqlTest : AdHocMiscellaneousQueryRelationalTestBase
{
    public AdHocMiscellaneousQueryMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;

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

    protected override async Task Seed30915(
        Context30915 context
    )
    {
        context.Statuses.AddRange(
            new Context30915.PickupStatus30915
            {
                PickupStatusId = 1,
                Name = "Active",
            },
            new Context30915.PickupStatus30915
            {
                PickupStatusId = 2,
                Name = "NoRequests",
            },
            new Context30915.PickupStatus30915
            {
                PickupStatusId = 3,
                Name = "Busy",
            });

        context.Requests.AddRange(
            new Context30915.PickupRequest30915
            {
                PickupStatusId = 1,
                Priority = 5,
            },
            new Context30915.PickupRequest30915
            {
                PickupStatusId = 1,
                Priority = null,
            },
            new Context30915.PickupRequest30915
            {
                PickupStatusId = 3,
                Priority = 7,
            });

        await context.SaveChangesAsync();
    }

    public override async Task Multiple_different_entity_type_from_different_namespaces(
        bool async
    )
    {
        var contextFactory = await InitializeNonSharedTest<Context23981>();
        await using var context = contextFactory.CreateDbContext();
        var query = context
            .Set<TestQuery>()
            .FromSqlRaw("SELECT CAST(NULL AS SIGNED) AS `MyValue`");

        _ = async
            ? await query.ToListAsync()
            : query.ToList();
    }

    public override async Task Mapping_JsonElement_property_throws_a_meaningful_exception()
    {
        var contextFactory = await InitializeNonSharedTest<Context34752>();
        await using var context = contextFactory.CreateDbContext();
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
