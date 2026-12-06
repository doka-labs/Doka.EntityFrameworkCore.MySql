namespace Doka.EntityFrameworkCore.MySql.RuntimeSmoke;

public static partial class Program
{
    /// <summary>
    /// Runs basic provider checks against the generated compiled model.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="supportsQueryExecution">Whether the current runtime supports dynamic query compilation.</param>
    [RequiresUnreferencedCode(
        "This smoke verifies the documented trimmed runtime path for the compiled-model baseline.")]
    [RequiresDynamicCode("This smoke verifies the documented NativeAOT runtime path for the compiled-model baseline.")]
    private static async Task RunBasicCompiledModelSmokeAsync(
        bool supportsQueryExecution,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await ResetDatabaseAsync(BasicDatabaseName, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var connectionString = CreateConnectionString(BasicDatabaseName);
        var options = new DbContextOptionsBuilder<BasicSmokeContext>()
            .UseMySql(connectionString, s_mySql84)
            .UseModel(CompiledModelAccessor.GetBasicModel())
            .Options;

        await using var context = new BasicSmokeContext(options);
        if (supportsQueryExecution)
        {
            await context
                .Database
                .EnsureCreatedAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        else
        {
            await CreateBasicNativeAotSchemaAsync(context, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }

        context.BasicEntities.Add(
            new BasicSmokeEntity
            {
                Name = "runtime-smoke",
            });

        await context
            .SaveChangesAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!supportsQueryExecution)
        {
            if (context
                    .ChangeTracker
                    .Entries<BasicSmokeEntity>()
                    .Single()
                    .Entity
                    .Id
                <= 0)
            {
                throw new InvalidOperationException(
                    "The NativeAOT basic smoke path did not complete the expected generated-value insert baseline.");
            }

            return;
        }

        if (!await HasRuntimeSmokeBasicEntityAsync(context, cancellationToken: cancellationToken))
        {
            throw new InvalidOperationException(
                "The compiled-model basic smoke query did not execute through the MySQL provider path.");
        }
    }

    /// <summary>
    /// Runs spatial provider checks against the generated compiled model.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="supportsQueryExecution">Whether the current runtime supports dynamic query compilation.</param>
    [RequiresUnreferencedCode(
        "This smoke verifies the documented trimmed runtime path for the spatial compiled-model baseline.")]
    [RequiresDynamicCode(
        "This smoke verifies the documented NativeAOT runtime path for the spatial compiled-model baseline.")]
    private static async Task RunSpatialCompiledModelSmokeAsync(
        bool supportsQueryExecution,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await ResetDatabaseAsync(SpatialDatabaseName, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var connectionString = CreateConnectionString(SpatialDatabaseName);
        var options = new DbContextOptionsBuilder<SpatialSmokeContext>()
            .UseMySql(connectionString, s_mySql84, mySqlOptions => mySqlOptions.UseNetTopologySuite())
            .UseModel(CompiledModelAccessor.GetSpatialModel())
            .Options;

        await using var context = new SpatialSmokeContext(options);
        if (supportsQueryExecution)
        {
            await context
                .Database
                .EnsureCreatedAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        else
        {
            await CreateSpatialNativeAotSchemaAsync(context, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }

        context.SpatialEntities.Add(
            new SpatialSmokeEntity
            {
                Location = new Point(13.4050, 52.5200)
                {
                    SRID = 4326,
                },
            });

        await context
            .SaveChangesAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!supportsQueryExecution)
        {
            if (context
                    .ChangeTracker
                    .Entries<SpatialSmokeEntity>()
                    .Single()
                    .Entity
                    .Id
                <= 0)
            {
                throw new InvalidOperationException(
                    "The NativeAOT spatial smoke path did not complete the expected generated-value insert baseline.");
            }

            return;
        }

        if (!await HasRuntimeSmokeSpatialEntityAsync(context, cancellationToken: cancellationToken))
        {
            throw new InvalidOperationException(
                "The compiled-model spatial smoke query did not execute through the approved spatial translation path.");
        }
    }

    /// <summary>
    /// Creates the basic provider schema used by the NativeAOT runtime smoke.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task CreateBasicNativeAotSchemaAsync(
        BasicSmokeContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entityType = context.Model.FindEntityType(typeof(BasicSmokeEntity))
            ?? throw new InvalidOperationException(
                "The NativeAOT basic smoke path could not resolve the compiled entity type.");

        var storeObject = StoreObjectIdentifier.Table(
            entityType.GetTableName()
            ?? throw new InvalidOperationException(
                "The NativeAOT basic smoke path could not resolve the compiled table name."),
            entityType.GetSchema());

        var idColumnName = entityType
                .FindProperty(nameof(BasicSmokeEntity.Id))
                ?.GetColumnName(storeObject)
            ?? throw new InvalidOperationException(
                "The NativeAOT basic smoke path could not resolve the compiled Id column name.");

        var nameColumnName = entityType
                .FindProperty(nameof(BasicSmokeEntity.Name))
                ?.GetColumnName(storeObject)
            ?? throw new InvalidOperationException(
                "The NativeAOT basic smoke path could not resolve the compiled Name column name.");

        var createTableSql = $"""
            CREATE TABLE {DelimitIdentifier(storeObject.Name)} (
                {DelimitIdentifier(idColumnName)} int NOT NULL AUTO_INCREMENT,
                {DelimitIdentifier(nameColumnName)} longtext NOT NULL,
                PRIMARY KEY ({DelimitIdentifier(idColumnName)})
            ) CHARACTER SET utf8mb4;
            """;

        await context
            .Database
            .ExecuteSqlRawAsync(createTableSql, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Creates the spatial schema used by the NativeAOT runtime smoke.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task CreateSpatialNativeAotSchemaAsync(
        SpatialSmokeContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entityType = context.Model.FindEntityType(typeof(SpatialSmokeEntity))
            ?? throw new InvalidOperationException(
                "The NativeAOT spatial smoke path could not resolve the compiled entity type.");

        var storeObject = StoreObjectIdentifier.Table(
            entityType.GetTableName()
            ?? throw new InvalidOperationException(
                "The NativeAOT spatial smoke path could not resolve the compiled table name."),
            entityType.GetSchema());

        var idColumnName = entityType
                .FindProperty(nameof(SpatialSmokeEntity.Id))
                ?.GetColumnName(storeObject)
            ?? throw new InvalidOperationException(
                "The NativeAOT spatial smoke path could not resolve the compiled Id column name.");

        var locationColumnName = entityType
                .FindProperty(nameof(SpatialSmokeEntity.Location))
                ?.GetColumnName(storeObject)
            ?? throw new InvalidOperationException(
                "The NativeAOT spatial smoke path could not resolve the compiled Location column name.");

        var createTableSql = $"""
            CREATE TABLE {DelimitIdentifier(storeObject.Name)} (
                {DelimitIdentifier(idColumnName)} int NOT NULL AUTO_INCREMENT,
                {DelimitIdentifier(locationColumnName)} point NOT NULL /*!80003 SRID 4326 */,
                PRIMARY KEY ({DelimitIdentifier(idColumnName)})
            ) CHARACTER SET utf8mb4;
            """;

        await context
            .Database
            .ExecuteSqlRawAsync(createTableSql, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Checks the basic smoke query using a cancellation-aware enumerator.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task<bool> HasRuntimeSmokeBasicEntityAsync(
        BasicSmokeContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var enumerator = GetRuntimeSmokeBasicEntities(context)
            .GetAsyncEnumerator(cancellationToken);

        return await enumerator.MoveNextAsync();
    }

    /// <summary>
    /// Creates the deferred basic query consumed by the cancellation-aware smoke enumerator.
    /// </summary>
    /// <param name="context">The compiled-model context that owns the query.</param>
    /// <returns>The deferred query; the consumer supplies cancellation during enumeration.</returns>

    // WHY: Building the query performs no I/O; GetAsyncEnumerator receives the caller token.
    private static IAsyncEnumerable<BasicSmokeEntity> GetRuntimeSmokeBasicEntities(
        BasicSmokeContext context
    )
    {
        return context
            .BasicEntities
            .Where(entity => entity.Name == "runtime-smoke")
            .AsAsyncEnumerable();
    }

    /// <summary>
    /// Checks the spatial smoke query using a cancellation-aware enumerator.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task<bool> HasRuntimeSmokeSpatialEntityAsync(
        SpatialSmokeContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var enumerator = GetRuntimeSmokeSpatialEntities(context)
            .GetAsyncEnumerator(cancellationToken);

        return await enumerator.MoveNextAsync();
    }

    /// <summary>
    /// Creates the deferred spatial query consumed by the cancellation-aware smoke enumerator.
    /// </summary>
    /// <param name="context">The compiled-model context that owns the query.</param>
    /// <returns>The deferred query; the consumer supplies cancellation during enumeration.</returns>

    // WHY: Building the query performs no I/O; GetAsyncEnumerator receives the caller token.
    private static IAsyncEnumerable<SpatialSmokeEntity> GetRuntimeSmokeSpatialEntities(
        SpatialSmokeContext context
    )
    {
        return context
            .SpatialEntities
            .Where(entity => EF.Functions.DistanceSphere(entity.Location, entity.Location) < 1d)
            .AsAsyncEnumerable();
    }

    public sealed class BasicSmokeContext : DbContext
    {
        [RequiresUnreferencedCode(
            "The compiled-model runtime smoke intentionally exercises the trimmed EF Core runtime path.")]
        [RequiresDynamicCode(
            "The compiled-model runtime smoke intentionally exercises the NativeAOT EF Core runtime path.")]
        public BasicSmokeContext() { }

        [RequiresUnreferencedCode(
            "The compiled-model runtime smoke intentionally exercises the trimmed EF Core runtime path.")]
        [RequiresDynamicCode(
            "The compiled-model runtime smoke intentionally exercises the NativeAOT EF Core runtime path.")]
        public BasicSmokeContext(
            DbContextOptions<BasicSmokeContext> options
        ) : base(options) { }

        public DbSet<BasicSmokeEntity> BasicEntities => Set<BasicSmokeEntity>();

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder
        )
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseMySql(CreateConnectionString(BasicDatabaseName), s_mySql84);
            }
        }
    }

    public sealed class SpatialSmokeContext : DbContext
    {
        [RequiresUnreferencedCode(
            "The spatial compiled-model runtime smoke intentionally exercises the trimmed EF Core runtime path.")]
        [RequiresDynamicCode(
            "The spatial compiled-model runtime smoke intentionally exercises the NativeAOT EF Core runtime path.")]
        public SpatialSmokeContext() { }

        [RequiresUnreferencedCode(
            "The spatial compiled-model runtime smoke intentionally exercises the trimmed EF Core runtime path.")]
        [RequiresDynamicCode(
            "The spatial compiled-model runtime smoke intentionally exercises the NativeAOT EF Core runtime path.")]
        public SpatialSmokeContext(
            DbContextOptions<SpatialSmokeContext> options
        ) : base(options) { }

        public DbSet<SpatialSmokeEntity> SpatialEntities => Set<SpatialSmokeEntity>();

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder
        )
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseMySql(
                    CreateConnectionString(SpatialDatabaseName),
                    s_mySql84,
                    mySqlOptions => mySqlOptions.UseNetTopologySuite());
            }
        }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<SpatialSmokeEntity>(entity =>
            {
                entity
                    .Property(item => item.Location)
                    .HasSrid(4326);

                entity
                    .HasIndex(item => item.Location)
                    .IsSpatial();
            });
        }
    }

    public sealed class BasicSmokeEntity
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    public sealed class SpatialSmokeEntity
    {
        public int Id { get; set; }

        public Point Location { get; set; } = null!;
    }
}
