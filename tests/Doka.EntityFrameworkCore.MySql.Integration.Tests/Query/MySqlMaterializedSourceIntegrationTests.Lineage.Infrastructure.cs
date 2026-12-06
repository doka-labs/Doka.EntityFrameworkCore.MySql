namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    private const string NamedFirstTable = "IntBoundNamedFirst";
    private const string NamedSecondTable = "IntBoundNamedSecond";
    private const string NamedTargetTable = "IntBoundNamedTargets";

    /// <summary>Creates the named lineage fixture with cancellable database work.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<NamedLineageFixture> CreateNamedLineageFixtureAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        var probe = new BindingCommandProbe();
        var options = IntegrationTestDbContextOptions
            .Create<NamedLineageContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target))
            .AddInterceptors(probe)
            .Options;

        var context = new NamedLineageContext(options);

        try
        {
            await DropNamedLineageTablesAsync(context, cancellationToken);
            await context.Database.ExecuteSqlRawAsync(context.Database.GenerateCreateScript(), cancellationToken);
            context.Targets.AddRange(
                new NamedLineageTarget
                {
                    Id = 11,
                    Name = "first-target",
                },
                new NamedLineageTarget
                {
                    Id = 22,
                    Name = "second-target",
                });

            // WHY: Equal keys in both named mappings make a lost mapping identity
            // return the other target instead of passing because the key is unique.
            context
                .Set<NamedLineageNode>("First")
                .Add(
                    new NamedLineageNode
                    {
                        Id = 1,
                        TargetId = 11,
                    });

            context
                .Set<NamedLineageNode>("Second")
                .Add(
                    new NamedLineageNode
                    {
                        Id = 1,
                        TargetId = 22,
                    });

            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();
            probe.Reset();

            return new NamedLineageFixture(context, probe);
        }
        catch
        {
            await context.DisposeAsync();

            throw;
        }
    }

    /// <summary>Drops the named lineage tables using the caller's cancellation policy.</summary>
    /// <param name="context">The context whose mapped test tables are removed.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static Task<int> DropNamedLineageTablesAsync(
        NamedLineageContext context,
        CancellationToken cancellationToken
    ) => context.Database.ExecuteSqlRawAsync(
        $"DROP TABLE IF EXISTS `{NamedFirstTable}`, `{NamedSecondTable}`; DROP TABLE IF EXISTS `{NamedTargetTable}`;",
        cancellationToken);

    // WHY: Disposal runs database or container cleanup over asynchronous I/O; a synchronous Dispose would block on it.
    private sealed class NamedLineageFixture : IAsyncDisposable
    {
        public NamedLineageFixture(
            NamedLineageContext context,
            BindingCommandProbe probe
        )
        {
            Context = context;
            Probe = probe;
        }

        public NamedLineageContext Context { get; }

        public BindingCommandProbe Probe { get; }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await DropNamedLineageTablesAsync(Context, CancellationToken.None);
            }
            finally
            {
                await Context.DisposeAsync();
            }
        }
    }

    private sealed class NamedLineageContext : DbContext
    {
        public NamedLineageContext(
            DbContextOptions<NamedLineageContext> options
        ) : base(options) { }

        public DbSet<NamedLineageTarget> Targets => Set<NamedLineageTarget>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.SharedTypeEntity<NamedLineageNode>(
                "First",
                entity =>
                {
                    entity.ToTable(NamedFirstTable);
                    entity.HasKey(row => row.Id);
                    entity
                        .Property(row => row.Id)
                        .ValueGeneratedNever();

                    entity
                        .Property(row => row.TargetId)
                        .HasColumnName("FirstTargetId");

                    entity
                        .HasOne(row => row.Target)
                        .WithMany()
                        .HasForeignKey(row => row.TargetId);
                });

            modelBuilder.SharedTypeEntity<NamedLineageNode>(
                "Second",
                entity =>
                {
                    entity.ToTable(NamedSecondTable);
                    entity.HasKey(row => row.Id);
                    entity
                        .Property(row => row.Id)
                        .ValueGeneratedNever();

                    entity
                        .Property(row => row.TargetId)
                        .HasColumnName("SecondTargetId");

                    entity
                        .HasOne(row => row.Target)
                        .WithMany()
                        .HasForeignKey(row => row.TargetId);
                });

            modelBuilder.Entity<NamedLineageTarget>(entity =>
            {
                entity.ToTable(NamedTargetTable);
                entity
                    .Property(row => row.Id)
                    .ValueGeneratedNever();

                entity
                    .Property(row => row.Name)
                    .HasMaxLength(64);
            });
        }
    }

    private sealed class NamedLineageNode
    {
        public int Id { get; init; }

        public int TargetId { get; init; }

        public NamedLineageTarget Target { get; init; } = null!;
    }

    private sealed class NamedLineageTarget
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }
}
