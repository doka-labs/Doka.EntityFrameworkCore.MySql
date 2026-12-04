namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlComprehensiveCoverageTests
{
    // ======================================================================
    // -- External-only MySQL 8.0 legacy checks --
    // ======================================================================

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql80)]
    public async Task MySql80_crud_and_query_parity()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MySql80);
        await using var context = new ParityContext(
            CreateOptions<ParityContext>(
                connectionString,
                MySqlServerVersion.MySql(
                    new Version(8, 0, 0),
                    MySqlServerVersionCompatibilityMode.AllowUnsupported)));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ParityItems`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `ParityItems` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(200) NOT NULL, `Value` double NOT NULL, `CreatedAt` datetime(6) NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        try
        {
            // CRUD.
            context.Items.Add(
                new ParityItem
                {
                    Name = "Hello World",
                    Value = 42.5,
                    CreatedAt = new DateTime(2025, 1, 15, 10, 0, 0),
                });

            context.Items.Add(
                new ParityItem
                {
                    Name = "Goodbye",
                    Value = 7.0,
                    CreatedAt = new DateTime(2025, 6, 1, 0, 0, 0),
                });

            // Act
            // WHY: This case owns the dependent create/read/update/delete lifecycle.
            await context.SaveChangesAsync();
            var insertedCount = await context.Items.CountAsync();

            // Update + Delete.
            var item = await context.Items.FirstAsync();
            item.Name = "Updated";
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var updatedName = (await context.Items.FindAsync(item.Id))!.Name;

            context.Items.Remove(
                await context
                    .Items
                    .OrderBy(e => e.Id)
                    .LastAsync());

            await context.SaveChangesAsync();

            var remainingCount = await context.Items.CountAsync();

            // Assert
            Assert.Equal(2, insertedCount);
            Assert.Equal("Updated", updatedName);
            Assert.Equal(1, remainingCount);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ParityItems`;");
        }
    }

    // ======================================================================
    // -- MariaDB 11.4 Parity --
    // ======================================================================

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task MariaDb114_crud_and_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MariaDb114,
        "contains",
        1,
        CancellationToken.None);

    /// <summary>Checks the legacy server's substring translation independently from CRUD.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql80)]
    public Task MySql80_contains_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MySql80,
        "contains",
        1,
        CancellationToken.None);

    /// <summary>Checks the legacy server's prefix translation independently from substring matching.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql80)]
    public Task MySql80_starts_with_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MySql80,
        "starts",
        1,
        CancellationToken.None);

    /// <summary>Checks the legacy server's day arithmetic on one deterministic seeded row.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql80)]
    public Task MySql80_datetime_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MySql80,
        "days",
        25,
        CancellationToken.None);

    /// <summary>Checks the legacy server's scalar absolute-value translation.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql80)]
    public Task MySql80_absolute_value_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MySql80,
        "absolute",
        42.5,
        CancellationToken.None);

    /// <summary>Checks suffix translation on MariaDB independently from the substring probe.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task MariaDb114_ends_with_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MariaDb114,
        "ends",
        1,
        CancellationToken.None);

    /// <summary>Checks absolute-value translation for a negative MariaDB input.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task MariaDb114_absolute_value_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MariaDb114,
        "absolute",
        5,
        CancellationToken.None);

    /// <summary>Checks calendar-month translation on one deterministic MariaDB row.</summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task MariaDb114_datetime_query_parity() => VerifyParityQueryAsync(
        IntegrationDatabaseTarget.MariaDb114,
        "months",
        5,
        CancellationToken.None);

    /// <summary>Verifies the parity query contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="scenario">The string, numeric, or temporal parity query to execute.</param>
    /// <param name="expected">The expected scalar result of the parity query.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyParityQueryAsync(
        IntegrationDatabaseTarget target,
        string scenario,
        double expected,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);
        await using var context =
            new ParityContext(CreateOptions<ParityContext>(connectionString, GetServerVersion(target)));

        await context.Database.ExecuteSqlRawAsync(
            "DROP TABLE IF EXISTS `ParityItems`;",
            cancellationToken: cancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `ParityItems` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(200) NOT NULL, `Value` double NOT NULL, `CreatedAt` datetime(6) NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;",
            cancellationToken: cancellationToken);

        try
        {
            var mariaDb = target == IntegrationDatabaseTarget.MariaDb114;
            context.Items.AddRange(
                new ParityItem
                {
                    Name = mariaDb
                        ? "MariaDB Test"
                        : "Hello World",
                    Value = mariaDb
                        ? 99.9
                        : 42.5,
                    CreatedAt = mariaDb
                        ? new DateTime(2025, 3, 1, 12, 0, 0)
                        : new DateTime(2025, 1, 15, 10, 0, 0),
                },
                new ParityItem
                {
                    Name = mariaDb
                        ? "Another"
                        : "Goodbye",
                    Value = mariaDb
                        ? -5
                        : 7,
                    CreatedAt = mariaDb
                        ? new DateTime(2025, 7, 20, 8, 0, 0)
                        : new DateTime(2025, 6, 1),
                });

            await context.SaveChangesAsync(cancellationToken: cancellationToken);
            var contains = mariaDb
                ? "MariaDB"
                : "Hello";

            // Act
            var actual = scenario switch
            {
                "contains" =>
                    await context.Items.CountAsync(
                        item => item.Name.Contains(contains),
                        cancellationToken: cancellationToken),
                "starts" =>
                    await context.Items.CountAsync(
                        item => item.Name.StartsWith("Good"),
                        cancellationToken: cancellationToken),
                "ends" =>
                    await context.Items.CountAsync(
                        item => item.Name.EndsWith("Test"),
                        cancellationToken: cancellationToken),
                "days" =>
                    (await context
                        .Items
                        .OrderBy(item => item.Id)
                        .Select(item => item.CreatedAt.AddDays(10))
                        .FirstAsync(cancellationToken: cancellationToken)).Day,
                "months" =>
                    (await context
                        .Items
                        .OrderBy(item => item.Id)
                        .Select(item => item.CreatedAt.AddMonths(2))
                        .FirstAsync(cancellationToken: cancellationToken)).Month,
                "absolute" when mariaDb =>
                    await context
                        .Items
                        .Where(item => item.Value < 0)
                        .Select(item => Math.Abs(item.Value))
                        .FirstAsync(cancellationToken: cancellationToken),
                "absolute" =>
                    await context
                        .Items
                        .OrderBy(item => item.Id)
                        .Select(item => Math.Abs(item.Value))
                        .FirstAsync(cancellationToken: cancellationToken),
                _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
            };

            // Assert
            Assert.Equal(expected, actual, 1);
        }
        finally
        {
            // WHY: Teardown must remove the table even when the scenario's caller canceled.
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ParityItems`;", CancellationToken.None);
        }
    }

    // ======================================================================
    // -- Entities / Contexts --
    // ======================================================================

    private sealed class ParityItem
    {
        public int Id { get; init; }
        public string Name { get; set; } = "";
        public double Value { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    private sealed class ParityContext : DbContext
    {
        public ParityContext(
            DbContextOptions<ParityContext> o
        ) : base(o) { }

        public DbSet<ParityItem> Items => Set<ParityItem>();

        protected override void OnModelCreating(
            ModelBuilder m
        )
        {
            m.Entity<ParityItem>(e =>
            {
                e.ToTable("ParityItems");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Name)
                    .HasMaxLength(200);
            });
        }
    }
}
