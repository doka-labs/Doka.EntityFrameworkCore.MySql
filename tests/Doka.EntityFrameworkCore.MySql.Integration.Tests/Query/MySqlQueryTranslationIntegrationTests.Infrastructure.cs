namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlQueryTranslationIntegrationTests
{
    private static DbContextOptions<QueryContext> CreateOptions(
        string connectionString,
        IntegrationDatabaseTarget target
    )
    {
        var builder = IntegrationTestDbContextOptions.Create<QueryContext>();
        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);
        builder.UseMySql(connectionString, serverVersion);

        return builder.Options;
    }

    private static DbContextOptions<JsonQueryContext> CreateJsonOptions(
        string connectionString,
        IntegrationDatabaseTarget target,
        IInterceptor? interceptor = null
    )
    {
        var builder = IntegrationTestDbContextOptions.Create<JsonQueryContext>();
        builder.UseMySql(connectionString, IntegrationTestEnvironment.GetServerVersion(target));

        if (interceptor is not null)
        {
            builder.AddInterceptors(interceptor);
        }

        return builder.Options;
    }

    /// <summary>Creates the integration tables with cancellable database work.</summary>
    /// <param name="context">The context whose mapped schema and seed rows are prepared.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task SetupAsync(
        QueryContext context,
        CancellationToken cancellationToken
    )
    {
        await context.Database.ExecuteSqlRawAsync(
            $"DROP TABLE IF EXISTS `{TableName}`;",
            cancellationToken: cancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            $"""
            CREATE TABLE `{TableName}` (
                `Id` int NOT NULL AUTO_INCREMENT,
                `Name` varchar(200) NOT NULL,
                `Value` double NOT NULL,
                `Category` varchar(50) NOT NULL,
                `CreatedAt` datetime(6) NOT NULL,
                `SignedValue` int NOT NULL,
                `SignedLongValue` bigint NOT NULL,
                `UnsignedValue` int unsigned NOT NULL,
                `UnsignedLongValue` bigint unsigned NOT NULL,
                `ShiftCount` int NOT NULL,
                `Token` binary(16) NOT NULL,
                CONSTRAINT `PK_{TableName}` PRIMARY KEY (`Id`)
            ) CHARACTER SET utf8mb4;
            """,
            cancellationToken: cancellationToken);
    }

    // WHY: Failure cleanup must complete after cancellation so later tests do not inherit leftover tables.
    private static async Task CleanupAsync(
        QueryContext context
    ) => await context.Database.ExecuteSqlRawAsync(
        $"DROP TABLE IF EXISTS `{TableName}`;",
        CancellationToken.None);

    /// <summary>Executes the cleanup json database scenario.</summary>
    /// <param name="context">The context whose mapped test tables are removed.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task CleanupJsonAsync(
        JsonQueryContext context,
        CancellationToken cancellationToken
    ) => await context.Database.ExecuteSqlRawAsync(
        "DROP TABLE IF EXISTS `IntJsonItems`;",
        cancellationToken: cancellationToken);

    private sealed class QueryItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public double Value { get; init; }
        public string Category { get; init; } = "";
        public DateTime CreatedAt { get; init; }
        public int SignedValue { get; init; }
        public long SignedLongValue { get; init; }
        public uint UnsignedValue { get; init; }
        public ulong UnsignedLongValue { get; init; }
        public int ShiftCount { get; init; }
        public Guid Token { get; init; }
    }

    private sealed class QueryContext : DbContext
    {
        public QueryContext(
            DbContextOptions<QueryContext> options
        ) : base(options) { }

        public DbSet<QueryItem> Items => Set<QueryItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<QueryItem>(e =>
            {
                e.ToTable(TableName);
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Name)
                    .HasMaxLength(200);

                e
                    .Property(x => x.Category)
                    .HasMaxLength(50);
            });
        }
    }

    private sealed class JsonItem
    {
        public int Id { get; init; }
        public string Data { get; init; } = "{}";
    }

    private sealed class JsonQueryContext : DbContext
    {
        public JsonQueryContext(
            DbContextOptions<JsonQueryContext> options
        ) : base(options) { }

        public DbSet<JsonItem> Items => Set<JsonItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<JsonItem>(e =>
            {
                e.ToTable("IntJsonItems");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Data)
                    .HasColumnType("json");
            });
        }
    }

    private sealed class CommandCaptureInterceptor : DbCommandInterceptor
    {
        public List<string> CommandTexts { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            CommandTexts.Add(command.CommandText);

            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
