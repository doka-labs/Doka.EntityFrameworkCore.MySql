namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    private const string FilterSourceATable = "IntBoundFilterA";
    private const string FilterSourceBTable = "IntBoundFilterB";
    private const string FilterSourceCTable = "IntBoundFilterC";

    /// <summary>Creates the filter fixture with cancellable database work.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<FilterFixture> CreateFilterFixtureAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        var probe = new BindingCommandProbe();
        var options = IntegrationTestDbContextOptions
            .Create<FilterContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target))
            .AddInterceptors(probe)
            .Options;

        var context = new FilterContext(options);

        try
        {
            await DropFilterTablesAsync(context, cancellationToken);
            await context.Database.ExecuteSqlRawAsync(context.Database.GenerateCreateScript(), cancellationToken);

            for (var id = 1; id <= 6; id++)
            {
                context.Add(new FilterSourceA { Id = id });
                context.Add(new FilterSourceB { Id = id });
                context.Add(new FilterSourceC { Id = id });
            }

            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();
            probe.Reset();

            return new FilterFixture(context, probe);
        }
        catch
        {
            await context.DisposeAsync();

            throw;
        }
    }

    /// <summary>Drops the filter tables using the caller's cancellation policy.</summary>
    /// <param name="context">The context whose mapped test tables are removed.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static Task<int> DropFilterTablesAsync(
        FilterContext context,
        CancellationToken cancellationToken
    ) => context.Database.ExecuteSqlRawAsync(
        $"DROP TABLE IF EXISTS `{FilterSourceATable}`, `{FilterSourceBTable}`, `{FilterSourceCTable}`;",
        cancellationToken);

    // WHY: Disposal runs database or container cleanup over asynchronous I/O; a synchronous Dispose would block on it.
    private sealed class FilterFixture : IAsyncDisposable
    {
        public FilterFixture(
            FilterContext context,
            BindingCommandProbe probe
        )
        {
            Context = context;
            Probe = probe;
        }

        public FilterContext Context { get; }

        public BindingCommandProbe Probe { get; }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await DropFilterTablesAsync(Context, CancellationToken.None);
            }
            finally
            {
                await Context.DisposeAsync();
            }
        }
    }

    private sealed class FilterContext : DbContext
    {
        public FilterContext(
            DbContextOptions<FilterContext> options
        ) : base(options) { }

        public int MinimumAValue { get; set; } = 2;

        public int MinimumBValue { get; set; } = 4;

        private int MinimumCValue { get; } = 6;

        public DbSet<FilterSourceA> SourceA => Set<FilterSourceA>();

        public DbSet<FilterSourceB> SourceB => Set<FilterSourceB>();

        public DbSet<FilterSourceC> SourceC => Set<FilterSourceC>();

        // WHY: Separate context method calls exercise EF's generated filter parameter
        // names; separate navigation visitors would reuse the same parameter stem.
        private int ReadMinimumA() => MinimumAValue;

        private int ReadMinimumB() => MinimumBValue;

        private int ReadMinimumC() => MinimumCValue;

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<FilterSourceA>(entity =>
            {
                entity.ToTable(FilterSourceATable);
                entity
                    .Property(row => row.Id)
                    .ValueGeneratedNever();

                entity.HasQueryFilter(row => row.Id >= ReadMinimumA());
            });

            modelBuilder.Entity<FilterSourceB>(entity =>
            {
                entity.ToTable(FilterSourceBTable);
                entity
                    .Property(row => row.Id)
                    .ValueGeneratedNever();

                entity.HasQueryFilter(row => row.Id >= ReadMinimumB());
            });

            modelBuilder.Entity<FilterSourceC>(entity =>
            {
                entity.ToTable(FilterSourceCTable);
                entity
                    .Property(row => row.Id)
                    .ValueGeneratedNever();

                entity.HasQueryFilter(row => row.Id >= ReadMinimumC());
            });
        }
    }

    private sealed class FilterSourceA
    {
        public int Id { get; init; }
    }

    private sealed class FilterSourceB
    {
        public int Id { get; init; }
    }

    private sealed class FilterSourceC
    {
        public int Id { get; init; }
    }
}
