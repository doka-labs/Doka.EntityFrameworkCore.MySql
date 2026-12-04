namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Comprehensive integration tests to close all remaining coverage gaps:
/// - Scaffolding live round-trip (MySQL + MariaDB)
/// - external-only MySQL 8.0 legacy checks (CRUD, modeling, queries)
/// - MariaDB 11.4 parity (CRUD, modeling, queries)
/// - HiLo end-to-end through EF SaveChanges
/// - Idempotent migration script on live DB
/// - EnsureCreated / EnsureDeleted round-trip
/// </summary>
[IntegrationDatabaseTest]
public sealed partial class MySqlComprehensiveCoverageTests
{
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public async Task MariaDb114_regexp_works()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MariaDb114);
        await using var context = new ParityContext(
            CreateOptions<ParityContext>(connectionString, MySqlServerVersion.MariaDb(new Version(11, 4, 0))));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ParityItems`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `ParityItems` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(200) NOT NULL, `Value` double NOT NULL, `CreatedAt` datetime(6) NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        try
        {
            context.Items.Add(
                new ParityItem
                {
                    Name = "abc123",
                    Value = 0,
                    CreatedAt = DateTime.Now,
                });

            context.Items.Add(
                new ParityItem
                {
                    Name = "xyz",
                    Value = 0,
                    CreatedAt = DateTime.Now,
                });

            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            // Act
            var count = await context
                .Items
                .Where(e => EF.Functions.Regexp(e.Name, "[0-9]+"))
                .CountAsync();

            // Assert
            Assert.Equal(1, count);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ParityItems`;");
        }
    }

    // ======================================================================
    // -- HiLo End-to-End through EF SaveChanges --
    // ======================================================================

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task HiLo_generates_block_allocated_ids_on_mysql84()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MySql84);

        // seqName is a compile-time literal used as a HiLo sequence-table suffix;
        // the DDL that interpolates it below is fixture-controlled, not user input.
        var seqName = "HiLoE2ESeq";

        await using var conn = new MySqlConnection(connectionString);
        await conn.OpenAsync();

        await ExecuteRawAsync(conn, "DROP TABLE IF EXISTS `HiLoE2EItems`;", CancellationToken.None);
        await ExecuteRawAsync(conn, $"DROP TABLE IF EXISTS `__efsequence_{seqName}`;", CancellationToken.None);
        await ExecuteRawAsync(
            conn,
            $"CREATE TABLE `__efsequence_{seqName}` ("
            + "`id` TINYINT UNSIGNED NOT NULL,"
            + "`value` BIGINT NOT NULL,"
            + "`is_called` BOOLEAN NOT NULL,"
            + "PRIMARY KEY (`id`),"
            + "CHECK (`id` = 1)"
            + ") ENGINE=InnoDB;",
            CancellationToken.None);

        await ExecuteRawAsync(
            conn,
            $"INSERT INTO `__efsequence_{seqName}` (`id`, `value`, `is_called`) VALUES (1, 1, FALSE);",
            CancellationToken.None);

        await ExecuteRawAsync(
            conn,
            "CREATE TABLE `HiLoE2EItems` (`Id` int NOT NULL, `Name` varchar(100) NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;",
            CancellationToken.None);

        try
        {
            await using var context = new HiLoE2EContext(
                CreateOptions<HiLoE2EContext>(connectionString, MySqlServerVersion.MySql(new Version(8, 4, 0))));

            context.Items.Add(new HiLoE2EItem { Name = "First" });
            context.Items.Add(new HiLoE2EItem { Name = "Second" });
            await context.SaveChangesAsync();

            // Act
            var items = await context
                .Items
                .OrderBy(e => e.Id)
                .ToListAsync();

            // Assert
            Assert.Equal(2, items.Count);
            Assert.True(items[0].Id > 0, "First ID should be positive");
            Assert.True(items[1].Id > items[0].Id, "Second ID should be greater than first");
        }
        finally
        {
            await ExecuteRawAsync(conn, "DROP TABLE IF EXISTS `HiLoE2EItems`;", CancellationToken.None);
            await ExecuteRawAsync(conn, $"DROP TABLE IF EXISTS `__efsequence_{seqName}`;", CancellationToken.None);
        }
    }

    // ======================================================================
    // -- GROUP_CONCAT on MariaDB 11.4 --
    // ======================================================================

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public async Task MariaDb114_group_concat_executes()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MariaDb114);
        await using var context = new ParityContext(
            CreateOptions<ParityContext>(connectionString, MySqlServerVersion.MariaDb(new Version(11, 4, 0))));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ParityItems`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `ParityItems` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(200) NOT NULL, `Value` double NOT NULL, `CreatedAt` datetime(6) NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        try
        {
            context.Items.AddRange(
                new ParityItem
                {
                    Name = "A1",
                    Value = 1,
                    CreatedAt = DateTime.Now,
                },
                new ParityItem
                {
                    Name = "A2",
                    Value = 1,
                    CreatedAt = DateTime.Now,
                },
                new ParityItem
                {
                    Name = "B1",
                    Value = 2,
                    CreatedAt = DateTime.Now,
                });

            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            // Act
            var groups = await context
                .Items
                .GroupBy(e => e.Value)
                .Select(g => new
                {
                    Val = g.Key,
                    Names = string.Join(",", g.Select(e => e.Name)),
                })
                .OrderBy(g => g.Val)
                .ToListAsync();

            // Assert
            Assert.Equal(2, groups.Count);
            Assert.Contains("A1", groups[0].Names, StringComparison.Ordinal);
            Assert.Contains("A2", groups[0].Names, StringComparison.Ordinal);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ParityItems`;");
        }
    }

    // ======================================================================
    // -- Helpers --
    // ======================================================================

    private static DbContextOptions<T> CreateOptions<T>(
        string cs,
        MySqlServerVersion sv
    )
        where T : DbContext
    {
        var b = IntegrationTestDbContextOptions.Create<T>();
        b.UseMySql(cs, sv);

        return b.Options;
    }

    private static MySqlServerVersion GetServerVersion(
        IntegrationDatabaseTarget target
    ) => target == IntegrationDatabaseTarget.MySql80
        ? MySqlServerVersion.MySql(
            new Version(8, 0, 0),
            MySqlServerVersionCompatibilityMode.AllowUnsupported)
        : IntegrationTestEnvironment.GetServerVersion(target);

    private static string ReplaceDatabase(
        string cs,
        string db
    )
    {
        var csb = new MySqlConnectionStringBuilder(cs) { Database = db };

        return csb.ConnectionString;
    }

    /// <summary>Drops the database if exists using the caller's cancellation policy.</summary>
    /// <param name="cs">The connection string used to open the administrative connection.</param>
    /// <param name="db">The isolated test database to drop if it exists.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task DropDatabaseIfExistsAsync(
        string cs,
        string db,
        CancellationToken cancellationToken
    )
    {
        var csb = new MySqlConnectionStringBuilder(cs) { Database = string.Empty };
        await using var conn = new MySqlConnection(csb.ConnectionString);
        await conn.OpenAsync(cancellationToken: cancellationToken);
        await ExecuteRawAsync(conn, $"DROP DATABASE IF EXISTS `{db}`;", cancellationToken);
    }

    /// <summary>Executes the raw with the caller's cancellation token.</summary>
    /// <param name="conn">The open connection used to execute the command.</param>
    /// <param name="sql">The SQL command text to execute.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task ExecuteRawAsync(
        MySqlConnection conn,
        string sql,
        CancellationToken cancellationToken
    )
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(cancellationToken: cancellationToken);
    }

    private sealed class HiLoE2EItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
    }

    private sealed class HiLoE2EContext : DbContext
    {
        public HiLoE2EContext(
            DbContextOptions<HiLoE2EContext> o
        ) : base(o) { }

        public DbSet<HiLoE2EItem> Items => Set<HiLoE2EItem>();

        protected override void OnModelCreating(
            ModelBuilder m
        )
        {
            m.Entity<HiLoE2EItem>(e =>
            {
                e.ToTable("HiLoE2EItems");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Id)
                    .UseHiLo("HiLoE2ESeq");

                e
                    .Property(x => x.Name)
                    .HasMaxLength(100);
            });
        }
    }

    private sealed class SimpleItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
    }

    private sealed class SimpleParityContext : DbContext
    {
        public SimpleParityContext(
            DbContextOptions<SimpleParityContext> o
        ) : base(o) { }

        public DbSet<SimpleItem> Items => Set<SimpleItem>();

        protected override void OnModelCreating(
            ModelBuilder m
        )
        {
            m.Entity<SimpleItem>(e =>
            {
                e.ToTable("SimpleParityItems");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Name)
                    .HasMaxLength(200);
            });
        }
    }
}
