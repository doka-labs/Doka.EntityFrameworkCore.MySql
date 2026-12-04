namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies supported temporal precision against representative MySQL and
/// MariaDB servers.
/// </summary>
[IntegrationDatabaseTest]
public sealed class MySqlTemporalPrecisionIntegrationTests
{
    private const string TableName = "IntTemporalPrecisionItems";

    /// <summary>
    /// Verifies precision-six temporal round trips on MySQL 8.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task MySql84_round_trips_supported_temporal_precision() => VerifyTemporalPrecisionAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    /// <summary>
    /// Verifies precision-six temporal round trips on MariaDB 11.8.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task MariaDb118_round_trips_supported_temporal_precision() => VerifyTemporalPrecisionAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    /// <summary>Verifies supported temporal fractions survive a database round trip.</summary>
    /// <param name="target">The database target used for this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task VerifyTemporalPrecisionAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var builder = IntegrationTestDbContextOptions.Create<TemporalPrecisionContext>();
        builder.UseMySql(
            IntegrationTestEnvironment.GetConnectionString(target),
            IntegrationTestEnvironment.GetServerVersion(target));

        await using var context = new TemporalPrecisionContext(builder.Options);
        await DropTableAsync(context, cancellationToken);

        try
        {
            var fraction = TimeSpan.FromTicks(1234560);

            // Act
            var entity = new TemporalPrecisionEntity
            {
                Id = 1,
                DateTime = new DateTime(
                    2026,
                    9,
                    19,
                    12,
                    34,
                    56,
                    DateTimeKind.Unspecified).Add(fraction),
                Timestamp = new DateTime(
                    2026,
                    9,
                    19,
                    12,
                    34,
                    56,
                    DateTimeKind.Utc).Add(fraction),
                TimeOnly = new TimeOnly(12, 34, 56).Add(fraction),
                TimeSpan = TimeSpan.FromHours(27) + fraction,
            };

            await context.Database.ExecuteSqlRawAsync(
                context.Database.GenerateCreateScript(),
                cancellationToken);

            context.Add(entity);
            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();

            var actual = await context.Items
                .SingleAsync(cancellationToken);

            // Assert
            Assert.Equal(entity.DateTime, actual.DateTime);
            Assert.Equal(entity.Timestamp, actual.Timestamp);
            Assert.Equal(entity.TimeOnly, actual.TimeOnly);
            Assert.Equal(entity.TimeSpan, actual.TimeSpan);
        }
        finally
        {
            await DropTableAsync(context, CancellationToken.None);
        }
    }

    /// <summary>Drops the temporal table before setup or during explicit teardown.</summary>
    /// <param name="context">The context used for this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task DropTableAsync(
        TemporalPrecisionContext context,
        CancellationToken cancellationToken
    ) => await context.Database.ExecuteSqlRawAsync(
        $"DROP TABLE IF EXISTS `{TableName}`;",
        cancellationToken);

    private sealed class TemporalPrecisionContext : DbContext
    {
        public TemporalPrecisionContext(
            DbContextOptions<TemporalPrecisionContext> options
        ) : base(options) { }

        public DbSet<TemporalPrecisionEntity> Items => Set<TemporalPrecisionEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TemporalPrecisionEntity>(entity =>
            {
                entity.ToTable(TableName);
                entity.HasKey(item => item.Id);
                entity
                    .Property(item => item.DateTime)
                    .HasPrecision(6);

                entity
                    .Property(item => item.Timestamp)
                    .HasColumnType("timestamp(6)");

                entity
                    .Property(item => item.TimeOnly)
                    .HasPrecision(6);

                entity
                    .Property(item => item.TimeSpan)
                    .HasPrecision(6);
            });
        }
    }

    private sealed class TemporalPrecisionEntity
    {
        public int Id { get; init; }

        public DateTime DateTime { get; init; }

        public DateTime Timestamp { get; init; }

        public TimeOnly TimeOnly { get; init; }

        public TimeSpan TimeSpan { get; init; }
    }
}
