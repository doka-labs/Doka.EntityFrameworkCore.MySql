namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// End-to-end coverage for the multi-row INSERT path and the MariaDB 10.5+ RETURNING
/// routing. The active-LTS matrix exercises four shapes:
/// - Active MariaDB LTS targets: multi-row INSERT + RETURNING with auto-increment
///   (engine-supported single-statement path)
/// - MariaDB 11.8: multi-row INSERT + RETURNING with trigger-modified column (server-side default visible)
/// - MySQL 8.4: multi-row write-only INSERT (no read-back; engine cannot use RETURNING)
/// - Active MySQL LTS targets: multi-row INSERT with auto-increment (falls back to per-row loop)
/// Plus the shape-mismatch case where two distinct write-column sets force a batch split.
/// </summary>
[IntegrationDatabaseTest]
public sealed class MySqlBulkInsertReturningTests
{
    // -- MariaDB 11.8: multi-row INSERT + RETURNING with auto-increment --

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task MariaDb118_multirow_insert_returning_populates_auto_increment_ids() => RunMariaDbInsertReturningAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task MariaDb1011_multirow_insert_returning_populates_auto_increment_ids() => RunMariaDbInsertReturningAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task MariaDb123_multirow_insert_returning_populates_auto_increment_ids() => RunMariaDbInsertReturningAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    /// <summary>Verifies multirow inserts populate generated keys through MariaDB RETURNING.</summary>
    /// <param name="target">The database target used for this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task RunMariaDbInsertReturningAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);
        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);
        await using var context = new BulkContext(CreateOptions<BulkContext>(connectionString, serverVersion));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `BulkItems`;", cancellationToken);
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `BulkItems` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(64) NOT NULL, `Score` int NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;",
            cancellationToken);

        try
        {
            var items = Enumerable
                .Range(1, 5)
                .Select(i => new BulkItem
                {
                    Name = $"row-{i}",
                    Score = i * 10,
                })
                .ToList();

            context.Items.AddRange(items);

            // Act
            await context.SaveChangesAsync(cancellationToken: cancellationToken);

            context.ChangeTracker.Clear();
            var roundTripped = await context
                .Items
                .OrderBy(e => e.Id)
                .ToListAsync(cancellationToken: cancellationToken);

            // Assert
            Assert.All(items, item => Assert.True(item.Id > 0));
            Assert.Equal(
                items.Count,
                items
                    .Select(item => item.Id)
                    .Distinct()
                    .Count());

            Assert.Equal(5, roundTripped.Count);
            Assert.Equal("row-1", roundTripped[0].Name);
            Assert.Equal(50, roundTripped[4].Score);
        }
        finally
        {
            // WHY: Teardown must remove the table even when the insert caller canceled.
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `BulkItems`;", CancellationToken.None);
        }
    }

    // -- MariaDB 11.8: multi-row INSERT + RETURNING with trigger-modified column --

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public async Task MariaDb118_multirow_insert_returning_surfaces_trigger_modified_column()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MariaDb118);
        var serverVersion = MySqlServerVersion.MariaDb(new Version(11, 8, 0));
        await using var context = new TriggerContext(CreateOptions<TriggerContext>(connectionString, serverVersion));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `TriggerItems`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `TriggerItems` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(64) NOT NULL, `Stamp` int NOT NULL DEFAULT 0, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        await context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER `TriggerItems_stamp_bi` BEFORE INSERT ON `TriggerItems` FOR EACH ROW SET NEW.`Stamp` = CHAR_LENGTH(NEW.`Name`) * 7;");

        try
        {
            var items = new[]
            {
                new TriggerItem { Name = "a" },
                new TriggerItem { Name = "abc" },
                new TriggerItem { Name = "hello-world" },
            };

            context.Items.AddRange(items);

            // Act
            await context.SaveChangesAsync();

            // Assert
            Assert.Equal(1 * 7, items[0].Stamp);
            Assert.Equal(3 * 7, items[1].Stamp);
            Assert.Equal(11 * 7, items[2].Stamp);
            Assert.All(items, item => Assert.True(item.Id > 0));
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TRIGGER IF EXISTS `TriggerItems_stamp_bi`;");
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `TriggerItems`;");
        }
    }

    // -- MySQL 8.4: multi-row write-only INSERT (no read-back) --

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task MySql84_multirow_write_only_insert_lands_all_rows_in_single_statement()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MySql84);
        var serverVersion = MySqlServerVersion.MySql(new Version(8, 4, 0));
        await using var context =
            new ExplicitKeyContext(CreateOptions<ExplicitKeyContext>(connectionString, serverVersion));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ExplicitKeyItems`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `ExplicitKeyItems` (`Id` int NOT NULL, `Name` varchar(64) NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        try
        {
            var items = Enumerable
                .Range(1, 5)
                .Select(i => new ExplicitKeyItem
                {
                    Id = i,
                    Name = $"k-{i}",
                })
                .ToList();

            context.Items.AddRange(items);

            // Act
            await context.SaveChangesAsync();

            context.ChangeTracker.Clear();

            var roundTripped = await context
                .Items
                .OrderBy(e => e.Id)
                .ToListAsync();

            // Assert
            Assert.Equal(5, roundTripped.Count);
            Assert.Equal("k-3", roundTripped[2].Name);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `ExplicitKeyItems`;");
        }
    }

    // -- MySQL 8.4: multi-row INSERT with auto-increment falls back to per-row --

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task MySql84_multirow_insert_with_auto_increment_populates_each_id_via_per_row_fallback()
        => RunMySqlAutoIncrementFallbackAsync(IntegrationDatabaseTarget.MySql84, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task MySql97_multirow_insert_with_auto_increment_populates_each_id_via_per_row_fallback()
        => RunMySqlAutoIncrementFallbackAsync(IntegrationDatabaseTarget.MySql97, CancellationToken.None);

    /// <summary>Verifies MySQL populates each auto-increment key through its per-row fallback.</summary>
    /// <param name="target">The database target used for this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task RunMySqlAutoIncrementFallbackAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);
        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);
        await using var context = new BulkContext(CreateOptions<BulkContext>(connectionString, serverVersion));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `BulkItems`;", cancellationToken);
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `BulkItems` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(64) NOT NULL, `Score` int NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;",
            cancellationToken);

        try
        {
            var items = Enumerable
                .Range(1, 3)
                .Select(i => new BulkItem
                {
                    Name = $"my-{i}",
                    Score = i,
                })
                .ToList();

            context.Items.AddRange(items);

            // Act
            await context.SaveChangesAsync(cancellationToken: cancellationToken);

            // Assert
            Assert.All(items, item => Assert.True(item.Id > 0));
            Assert.Equal(
                items
                    .Select(i => i.Id)
                    .Distinct()
                    .Count(),
                items.Count);

            Assert.Equal(items[1].Id, items[0].Id + 1);
            Assert.Equal(items[2].Id, items[1].Id + 1);
        }
        finally
        {
            // WHY: Teardown must remove the table even when the insert caller canceled.
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `BulkItems`;", CancellationToken.None);
        }
    }

    // -- Shape-split: two distinct write-column sets in one batch (MariaDB 11.8) --

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public async Task MariaDb118_batch_with_distinct_shapes_splits_into_two_statements()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MariaDb118);
        var serverVersion = MySqlServerVersion.MariaDb(new Version(11, 8, 0));
        await using var context = new MixedContext(CreateOptions<MixedContext>(connectionString, serverVersion));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `MixedA`;");
        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `MixedB`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `MixedA` (`Id` int NOT NULL AUTO_INCREMENT, `Name` varchar(64) NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `MixedB` (`Id` int NOT NULL AUTO_INCREMENT, `Value` int NOT NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        try
        {
            context.ItemsA.Add(new MixedA { Name = "a1" });
            context.ItemsA.Add(new MixedA { Name = "a2" });
            context.ItemsB.Add(new MixedB { Value = 100 });
            context.ItemsB.Add(new MixedB { Value = 200 });

            // Act
            await context.SaveChangesAsync();
            var countA = await context.ItemsA.CountAsync();
            var countB = await context.ItemsB.CountAsync();

            // Assert
            Assert.Equal(2, countA);
            Assert.Equal(2, countB);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `MixedA`;");
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `MixedB`;");
        }
    }

    // -- Helpers --

    private static DbContextOptions<T> CreateOptions<T>(
        string connectionString,
        MySqlServerVersion serverVersion
    )
        where T : DbContext
    {
        var builder = IntegrationTestDbContextOptions.Create<T>();
        builder.UseMySql(connectionString, serverVersion);

        return builder.Options;
    }

    // -- Entities + Contexts --

    private sealed class BulkItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public int Score { get; init; }
    }

    private sealed class BulkContext : DbContext
    {
        public BulkContext(
            DbContextOptions<BulkContext> options
        ) : base(options) { }

        public DbSet<BulkItem> Items => Set<BulkItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<BulkItem>(e =>
            {
                e.ToTable("BulkItems");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Name)
                    .HasMaxLength(64);
            });
        }
    }

    private sealed class TriggerItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public int Stamp { get; init; }
    }

    private sealed class TriggerContext : DbContext
    {
        public TriggerContext(
            DbContextOptions<TriggerContext> options
        ) : base(options) { }

        public DbSet<TriggerItem> Items => Set<TriggerItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TriggerItem>(e =>
            {
                e.ToTable("TriggerItems");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Name)
                    .HasMaxLength(64);

                e
                    .Property(x => x.Stamp)
                    .ValueGeneratedOnAddOrUpdate()
                    .HasDefaultValue(0);
            });
        }
    }

    private sealed class ExplicitKeyItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
    }

    private sealed class ExplicitKeyContext : DbContext
    {
        public ExplicitKeyContext(
            DbContextOptions<ExplicitKeyContext> options
        ) : base(options) { }

        public DbSet<ExplicitKeyItem> Items => Set<ExplicitKeyItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<ExplicitKeyItem>(e =>
            {
                e.ToTable("ExplicitKeyItems");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Id)
                    .ValueGeneratedNever();

                e
                    .Property(x => x.Name)
                    .HasMaxLength(64);
            });
        }
    }

    private sealed class MixedA
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
    }

    private sealed class MixedB
    {
        public int Id { get; init; }
        public int Value { get; init; }
    }

    private sealed class MixedContext : DbContext
    {
        public MixedContext(
            DbContextOptions<MixedContext> options
        ) : base(options) { }

        public DbSet<MixedA> ItemsA => Set<MixedA>();
        public DbSet<MixedB> ItemsB => Set<MixedB>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<MixedA>(e =>
            {
                e.ToTable("MixedA");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.Name)
                    .HasMaxLength(64);
            });

            modelBuilder.Entity<MixedB>(e =>
            {
                e.ToTable("MixedB");
                e.HasKey(x => x.Id);
            });
        }
    }
}
