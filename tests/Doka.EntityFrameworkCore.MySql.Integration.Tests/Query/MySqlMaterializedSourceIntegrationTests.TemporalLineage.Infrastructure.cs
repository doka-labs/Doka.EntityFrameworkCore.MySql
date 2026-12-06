namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    private const string TemporalParentTable = "IntBoundTemporalParents";
    private const string TemporalParentHistoryTable = "IntBoundTemporalParentsHistory";
    private const string TemporalChildTable = "IntBoundTemporalChildren";
    private const string TemporalChildHistoryTable = "IntBoundTemporalChildrenHistory";
    private const string TemporalStartColumn = "ValidFrom";
    private const string TemporalEndColumn = "ValidTo";

    /// <summary>Creates the temporal lineage fixture with cancellable database work.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<TemporalLineageFixture> CreateTemporalLineageFixtureAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        var probe = new BindingCommandProbe();
        var options = IntegrationTestDbContextOptions
            .Create<TemporalLineageContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target))
            .AddInterceptors(probe)
            .Options;

        var context = new TemporalLineageContext(options);

        try
        {
            await DropTemporalLineageTablesAsync(context, cancellationToken);
            await CreateTemporalLineageTablesAsync(context, cancellationToken);
            var historicalNext = new BoundHistoricalChild
            {
                Id = 3,
                Name = "historical-next",
            };

            var currentNext = new BoundHistoricalChild
            {
                Id = 4,
                Name = "current-next",
            };

            var historicalChild = new BoundHistoricalChild
            {
                Id = 1,
                Name = "historical-child",
                Next = historicalNext,
            };

            var currentChild = new BoundHistoricalChild
            {
                Id = 2,
                Name = "current-parent-target",
            };

            var parent = new BoundHistoricalParent
            {
                Id = 1,
                Child = historicalChild,
            };

            context.AddRange(parent, currentChild, currentNext);
            await context.SaveChangesAsync(cancellationToken);
            parent.Child = currentChild;
            historicalChild.Name = "changed-child";
            historicalChild.Next = currentNext;
            historicalNext.Name = "changed-next";
            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();

            var parentPeriod = await context
                .Parents
                .TemporalAll()
                .Where(row => row.ChildId == 1)
                .Select(row => new HistoricalPeriod(
                    EF.Property<DateTime>(row, TemporalStartColumn),
                    EF.Property<DateTime>(row, TemporalEndColumn)))
                .SingleAsync(cancellationToken);

            var childPeriod = await context
                .Children
                .TemporalAll()
                .Where(row => row.Name == "historical-child")
                .Select(row => new HistoricalPeriod(
                    EF.Property<DateTime>(row, TemporalStartColumn),
                    EF.Property<DateTime>(row, TemporalEndColumn)))
                .SingleAsync(cancellationToken);

            var nextPeriod = await context
                .Children
                .TemporalAll()
                .Where(row => row.Name == "historical-next")
                .Select(row => new HistoricalPeriod(
                    EF.Property<DateTime>(row, TemporalStartColumn),
                    EF.Property<DateTime>(row, TemporalEndColumn)))
                .SingleAsync(cancellationToken);

            // WHY: Use the recorded common historical interval instead of a sleep or
            // the client clock, so both native and emulated temporal tables are stable.
            var from = Math.Max(parentPeriod.From.Ticks, Math.Max(childPeriod.From.Ticks, nextPeriod.From.Ticks));
            var to = Math.Min(parentPeriod.To.Ticks, Math.Min(childPeriod.To.Ticks, nextPeriod.To.Ticks));
            Assert.True(from < to, "The seeded historical versions must have a common nonempty interval.");
            var instant = new DateTime(from + (to - from) / 2, DateTimeKind.Utc);
            probe.Reset();

            return new TemporalLineageFixture(context, probe, instant);
        }
        catch
        {
            await context.DisposeAsync();

            throw;
        }
    }

    /// <summary>Creates the temporal lineage tables with cancellable database work.</summary>
    /// <param name="context">The context that supplies the temporal table schema.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task CreateTemporalLineageTablesAsync(
        TemporalLineageContext context,
        CancellationToken cancellationToken
    )
    {
        var model = context.GetService<IDesignTimeModel>()
            .Model;

        var operations = context
            .GetService<IMigrationsModelDiffer>()
            .GetDifferences(null, model.GetRelationalModel());

        var generator = context.GetService<IMigrationsSqlGenerator>();

        // WHY: Keep provider-owned temporal trigger and native-versioning command
        // boundaries intact, as in the existing temporal integration fixtures.
        foreach (var command in generator.Generate(operations, model))
        {
            await context.Database.ExecuteSqlRawAsync(command.CommandText, cancellationToken);
        }
    }

    /// <summary>Drops the temporal lineage tables using the caller's cancellation policy.</summary>
    /// <param name="context">The context whose mapped test tables are removed.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static Task<int> DropTemporalLineageTablesAsync(
        TemporalLineageContext context,
        CancellationToken cancellationToken
    ) => context.Database.ExecuteSqlRawAsync(
        $"""
        DROP TABLE IF EXISTS `{TemporalParentTable}`;
        DROP TABLE IF EXISTS `{TemporalChildTable}`;
        DROP TABLE IF EXISTS `{TemporalParentHistoryTable}`, `{TemporalChildHistoryTable}`;
        """,
        cancellationToken);

    // WHY: Disposal runs database or container cleanup over asynchronous I/O; a synchronous Dispose would block on it.
    private sealed class TemporalLineageFixture : IAsyncDisposable
    {
        public TemporalLineageFixture(
            TemporalLineageContext context,
            BindingCommandProbe probe,
            DateTime instant
        )
        {
            Context = context;
            Probe = probe;
            Instant = instant;
        }

        public TemporalLineageContext Context { get; }

        public BindingCommandProbe Probe { get; }

        public DateTime Instant { get; }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await DropTemporalLineageTablesAsync(Context, CancellationToken.None);
            }
            finally
            {
                await Context.DisposeAsync();
            }
        }
    }

    private sealed class TemporalLineageContext : DbContext
    {
        public TemporalLineageContext(
            DbContextOptions<TemporalLineageContext> options
        ) : base(options) { }

        public DbSet<BoundHistoricalParent> Parents => Set<BoundHistoricalParent>();

        public DbSet<BoundHistoricalChild> Children => Set<BoundHistoricalChild>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<BoundHistoricalParent>(entity =>
            {
                entity.ToTable(
                    TemporalParentTable,
                    table => table.IsTemporal(temporal =>
                    {
                        temporal.UseHistoryTable(TemporalParentHistoryTable);
                        temporal.HasPeriodStart(TemporalStartColumn);
                        temporal.HasPeriodEnd(TemporalEndColumn);
                    }));

                entity
                    .Property(row => row.Id)
                    .ValueGeneratedNever();

                entity
                    .HasOne(row => row.Child)
                    .WithMany()
                    .HasForeignKey(row => row.ChildId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BoundHistoricalChild>(entity =>
            {
                entity.ToTable(
                    TemporalChildTable,
                    table => table.IsTemporal(temporal =>
                    {
                        temporal.UseHistoryTable(TemporalChildHistoryTable);
                        temporal.HasPeriodStart(TemporalStartColumn);
                        temporal.HasPeriodEnd(TemporalEndColumn);
                    }));

                entity
                    .Property(row => row.Id)
                    .ValueGeneratedNever();

                entity
                    .Property(row => row.Name)
                    .HasMaxLength(64);

                entity
                    .HasOne(row => row.Next)
                    .WithMany()
                    .HasForeignKey(row => row.NextId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }

    private sealed record HistoricalPeriod(
        DateTime From,
        DateTime To
    );

    private sealed class BoundHistoricalParent
    {
        public int Id { get; init; }

        public int ChildId { get; init; }

        public BoundHistoricalChild Child { get; set; } = null!;
    }

    private sealed class BoundHistoricalChild
    {
        public int Id { get; init; }

        public string Name { get; set; } = string.Empty;

        public int? NextId { get; init; }

        public BoundHistoricalChild? Next { get; set; }
    }
}
