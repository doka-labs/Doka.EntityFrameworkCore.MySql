namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Live integration coverage for the parametrized INTERVAL translation. The previous
/// implementation only supported constant intervals (.AddDays(7)) because it emitted
/// the value through a raw SqlFragmentExpression; parametrized intervals
/// (.AddDays(parameter)) silently fell back to client evaluation. The sentinel function
/// pattern routes both shapes through DATE_ADD(dt, INTERVAL ? UNIT) so the database
/// performs the arithmetic regardless of whether the interval is a constant or a
/// parameter. The tests assert the result is filtered server-side via ToQueryString +
/// EXPLAIN-style behavior: when the query enumerates only the matching row, the WHERE
/// clause must have evaluated on the server.
/// </summary>
[IntegrationDatabaseTest]
public sealed class MySqlIntervalTranslationTests
{
    private const string TableName = "IntervalQueryItems";

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task Parametrized_AddDays_filters_server_side_on_mysql84() => await RunParametrizedAddDaysAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public async Task Parametrized_AddDays_filters_server_side_on_mysql97() => await RunParametrizedAddDaysAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public async Task Parametrized_AddDays_filters_server_side_on_mariadb1011() => await RunParametrizedAddDaysAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public async Task Parametrized_AddDays_filters_server_side_on_mariadb118() => await RunParametrizedAddDaysAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public async Task Parametrized_AddDays_filters_server_side_on_mariadb123() => await RunParametrizedAddDaysAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task Parametrized_AddHours_filters_server_side_on_mysql84() => await RunParametrizedAddHoursAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task Constant_AddDays_still_filters_server_side_on_mysql84() => await RunConstantAddDaysAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    /// <summary>Runs the parametrized add days integration scenario.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task RunParametrizedAddDaysAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);
        await using var context = new IntervalContext(CreateOptions(connectionString, target));
        await SetupAsync(context, cancellationToken);

        try
        {
            var anchor = new DateTime(
                2026,
                1,
                1,
                12,
                0,
                0,
                DateTimeKind.Utc);

            context.Items.Add(new IntervalItem { CreatedAt = anchor.AddDays(-5) });
            context.Items.Add(new IntervalItem { CreatedAt = anchor.AddDays(5) });
            await context
                .SaveChangesAsync(
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var offsetDays = 1;

            // Act
            var sql = context
                .Items
                .Where(i => i.CreatedAt.AddDays(offsetDays) > anchor)
                .ToQueryString();

            var matched = await context
                .Items
                .Where(i => i.CreatedAt.AddDays(offsetDays) > anchor)
                .CountAsync(
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            // Assert
            Assert.Contains("DATE_ADD(", sql, StringComparison.Ordinal);
            Assert.Contains("INTERVAL ", sql, StringComparison.Ordinal);
            Assert.Contains(" Day)", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(1, matched);
        }
        finally
        {
            await TearDownAsync(context)
                .ConfigureAwait(false);
        }
    }

    /// <summary>Runs the parametrized add hours integration scenario.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task RunParametrizedAddHoursAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);
        await using var context = new IntervalContext(CreateOptions(connectionString, target));
        await SetupAsync(context, cancellationToken);

        try
        {
            var anchor = new DateTime(
                2026,
                1,
                1,
                12,
                0,
                0,
                DateTimeKind.Utc);

            context.Items.Add(new IntervalItem { CreatedAt = anchor.AddHours(-2) });
            context.Items.Add(new IntervalItem { CreatedAt = anchor.AddHours(2) });
            await context
                .SaveChangesAsync(
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            var offsetHours = 1;

            // Act
            var sql = context
                .Items
                .Where(i => i.CreatedAt.AddHours(offsetHours) > anchor)
                .ToQueryString();

            var matched = await context
                .Items
                .Where(i => i.CreatedAt.AddHours(offsetHours) > anchor)
                .CountAsync(
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            // Assert
            Assert.Contains("DATE_ADD(", sql, StringComparison.Ordinal);
            Assert.Contains("INTERVAL ", sql, StringComparison.Ordinal);
            Assert.Contains(" Hour)", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(1, matched);
        }
        finally
        {
            await TearDownAsync(context)
                .ConfigureAwait(false);
        }
    }

    /// <summary>Runs the constant add days integration scenario.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task RunConstantAddDaysAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);
        await using var context = new IntervalContext(CreateOptions(connectionString, target));
        await SetupAsync(context, cancellationToken);

        try
        {
            var anchor = new DateTime(
                2026,
                1,
                1,
                12,
                0,
                0,
                DateTimeKind.Utc);

            context.Items.Add(new IntervalItem { CreatedAt = anchor.AddDays(-5) });
            context.Items.Add(new IntervalItem { CreatedAt = anchor.AddDays(5) });
            await context
                .SaveChangesAsync(
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            // Act
            var sql = context
                .Items
                .Where(i => i.CreatedAt.AddDays(1) > anchor)
                .ToQueryString();

            var matched = await context
                .Items
                .Where(i => i.CreatedAt.AddDays(1) > anchor)
                .CountAsync(
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            // Assert
            Assert.Contains("DATE_ADD(", sql, StringComparison.Ordinal);
            Assert.Contains("INTERVAL ", sql, StringComparison.Ordinal);
            Assert.Contains(" Day)", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(1, matched);
        }
        finally
        {
            await TearDownAsync(context)
                .ConfigureAwait(false);
        }
    }

    private static DbContextOptions<IntervalContext> CreateOptions(
        string connectionString,
        IntegrationDatabaseTarget target
    )
    {
        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);

        var builder = IntegrationTestDbContextOptions.Create<IntervalContext>();
        builder.UseMySql(connectionString, serverVersion);

        return builder.Options;
    }

    /// <summary>Creates the integration tables with cancellable database work.</summary>
    /// <param name="context">The context whose mapped schema and seed rows are prepared.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task SetupAsync(
        IntervalContext context,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new MySqlConnection(context.Database.GetConnectionString());
        await connection
            .OpenAsync(
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP TABLE IF EXISTS `{TableName}`;"
            + $"CREATE TABLE `{TableName}` ("
            + "  `Id` INT NOT NULL AUTO_INCREMENT,"
            + "  `CreatedAt` DATETIME(6) NOT NULL,"
            + "  PRIMARY KEY (`Id`)"
            + ") CHARACTER SET utf8mb4;";

        await command
            .ExecuteNonQueryAsync(
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    // WHY: Failure cleanup must complete after cancellation before this schema is reused.
    private static async Task TearDownAsync(
        IntervalContext context
    )
    {
        await using var connection = new MySqlConnection(context.Database.GetConnectionString());
        await connection
            .OpenAsync(CancellationToken.None)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP TABLE IF EXISTS `{TableName}`;";
        await command
            .ExecuteNonQueryAsync(CancellationToken.None)
            .ConfigureAwait(false);
    }

    private sealed class IntervalItem
    {
        public int Id { get; init; }

        public DateTime CreatedAt { get; init; }
    }

    private sealed class IntervalContext : DbContext
    {
        public IntervalContext(
            DbContextOptions<IntervalContext> options
        ) : base(options) { }

        public DbSet<IntervalItem> Items => Set<IntervalItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<IntervalItem>(builder =>
            {
                builder.ToTable(TableName);
                builder.HasKey(item => item.Id);
                builder
                    .Property(item => item.CreatedAt)
                    .HasColumnType("datetime(6)");
            });
        }
    }
}
