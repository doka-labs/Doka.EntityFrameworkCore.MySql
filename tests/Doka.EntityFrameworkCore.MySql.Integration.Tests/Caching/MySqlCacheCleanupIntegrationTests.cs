namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Verifies bounded cache cleanup against the selected database engines.</summary>
[IntegrationDatabaseTest]
public sealed class MySqlCacheCleanupIntegrationTests
{
    /// <summary>Reports each selected engine for the public DI cleanup contract.</summary>
    public static TheoryData<string> SelectedTargets => CreateSelectedTargets();

    /// <summary>Reports each selected engine and cleanup-concurrency variant.</summary>
    public static TheoryData<string, bool, int, bool> CleanupCases => CreateCleanupCases();

    /// <summary>Reports each selected engine and binary-key access mode.</summary>
    public static TheoryData<string, bool> BinaryKeyCases => CreateBinaryKeyCases();

    /// <summary>Reports each selected engine with and without deterministic lock-probe prioritization.</summary>
    public static TheoryData<string, bool> CleanupCandidateOrderCases
    {
        get
        {
            var cases = new TheoryData<string, bool>();

            foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
            {
                cases.Add(target.ToString(), false);
                cases.Add(target.ToString(), true);
            }

            return cases;
        }
    }

    /// <summary>Probe preparation must place the locked seed in the bounded batch regardless of elapsed setup time.</summary>
    /// <param name="targetName">The selected supported engine.</param>
    /// <param name="prioritizeProbe">Whether preparation must move the otherwise excluded seed to the first position.</param>
    [Theory]
    [MemberData(nameof(CleanupCandidateOrderCases))]
    public async Task Cleanup_probe_prioritization_uses_seed_order_instead_of_elapsed_wall_time(
        string targetName,
        bool prioritizeProbe
    )
    {
        // Arrange
        await using var store = await CacheIntegrationStore
            .CreateAsync(Enum.Parse<IntegrationDatabaseTarget>(targetName), CancellationToken.None)
            .ConfigureAwait(true);

        await store
            .ExecuteAsync(MySqlCacheSchema.GetCreateScript(store.SchemaName, store.TableName), CancellationToken.None)
            .ConfigureAwait(true);

        await store
            .InsertExpiredEntriesAsync(1005, CancellationToken.None)
            .ConfigureAwait(true);

        // WHY: Historical seed times reproduce arbitrarily slow setup without sleeps or a machine-speed assumption.
        await store
            .ExecuteAsync(
                $"UPDATE {store.QualifiedTableName} SET `ExpiresAtUtc` = '2020-01-01 00:00:00';",
                CancellationToken.None)
            .ConfigureAwait(true);

        await store
            .ExecuteForKeyAsync(
                $"UPDATE {store.QualifiedTableName} SET `ExpiresAtUtc` = '2020-01-01 00:00:01' "
                + "WHERE `Id` = CAST(@key AS BINARY);",
                "expired-0",
                CancellationToken.None)
            .ConfigureAwait(true);

        await using var observer = new MySqlConnection(store.ConnectionString);
        await observer
            .OpenAsync(CancellationToken.None)
            .ConfigureAwait(true);

        await using var command = new MySqlCommand(new MySqlCacheSql(store.QualifiedTableName).SelectExpired, observer);
        command.Parameters.AddWithValue("@batchSize", MySqlCacheDatabaseOperations.CleanupBatchSize);
        var candidateCount = 0;
        var probeMatches = 0;

        // Act
        if (prioritizeProbe)
        {
            await PrioritizeCleanupProbeRowAsync(store, "expired-0", CancellationToken.None)
                .ConfigureAwait(true);
        }

        await using var reader = await command
            .ExecuteReaderAsync(CancellationToken.None)
            .ConfigureAwait(true);

        while (await reader
            .ReadAsync(CancellationToken.None)
            .ConfigureAwait(true))
        {
            candidateCount++;

            if (reader
                .GetFieldValue<byte[]>(0)
                .AsSpan()
                .SequenceEqual("expired-0"u8))
            {
                probeMatches++;
            }
        }

        // Assert
        Assert.Equal(MySqlCacheDatabaseOperations.CleanupBatchSize, candidateCount);
        Assert.Equal(
            prioritizeProbe
                ? 1
                : 0,
            probeMatches);
    }

    /// <summary>Cleanup keeps binary candidate keys as binary SQL parameters.</summary>
    [Fact]
    public void Cleanup_command_preserves_binary_candidate_keys()
    {
        // Arrange
        var sql = new MySqlCacheSql("`DokaProbe`");
        using var command = new MySqlCommand();
        byte[] candidate = [0x88, 0x99, 0xAA, 0xBB, 0xCC, 0xDD];

        // Act
        sql.ConfigureDeleteExpiredCommand(command, [candidate]);

        // Assert
        Assert.Contains("FORCE INDEX (PRIMARY)", command.CommandText, StringComparison.Ordinal);

        var parameter = Assert.Single(command.Parameters);
        Assert.Equal(MySqlDbType.VarBinary, parameter.MySqlDbType);
        Assert.Equal(candidate, Assert.IsType<byte[]>(parameter.Value));
    }

    /// <summary>Verifies that DI forwards the cleanup clock on each selected engine.</summary>
    [Theory]
    [MemberData(nameof(SelectedTargets))]
    public Task Registered_time_provider_controls_public_DI_cleanup_schedule(
        string targetName
    ) => VerifyPublicDiCleanupScheduleAsync(Enum.Parse<IntegrationDatabaseTarget>(targetName), CancellationToken.None);

    /// <summary>Verifies bounded primary-key cleanup with and without overlapping upserts.</summary>
    [Theory]
    [MemberData(nameof(CleanupCases))]
    public Task Cleanup_uses_primary_ranges_preserves_upserts_and_continues_full_batches(
        string targetName,
        bool useAsync,
        int expiredCount,
        bool overlappingCleanup
    ) => VerifyConcurrentUpsertAsync(
        Enum.Parse<IntegrationDatabaseTarget>(targetName),
        useAsync,
        expiredCount,
        overlappingCleanup,
        CancellationToken.None);

    /// <summary>Verifies that cleanup deletes expired binary keys only.</summary>
    [Theory]
    [MemberData(nameof(BinaryKeyCases))]
    public Task Cleanup_deletes_expired_binary_keys_without_touching_live_entries(
        string targetName,
        bool useAsync
    ) => VerifyBinaryKeysAsync(Enum.Parse<IntegrationDatabaseTarget>(targetName), useAsync, CancellationToken.None);

    private static TheoryData<string> CreateSelectedTargets()
    {
        var cases = new TheoryData<string>();

        // WHY: Public xUnit theory methods cannot expose the internal target enum.
        foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
        {
            cases.Add(target.ToString());
        }

        return cases;
    }

    private static TheoryData<string, bool, int, bool> CreateCleanupCases()
    {
        var cases = new TheoryData<string, bool, int, bool>();

        foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
        {
            cases.Add(target.ToString(), false, 2, false);
            cases.Add(target.ToString(), true, 2, false);
            cases.Add(target.ToString(), false, 1005, false);
            cases.Add(target.ToString(), true, 1005, false);
            cases.Add(target.ToString(), false, 1005, true);
            cases.Add(target.ToString(), true, 1005, true);
        }

        return cases;
    }

    private static TheoryData<string, bool> CreateBinaryKeyCases()
    {
        var cases = new TheoryData<string, bool>();

        foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
        {
            cases.Add(target.ToString(), false);
            cases.Add(target.ToString(), true);
        }

        return cases;
    }

    /// <summary>Verifies cache keys retain ordinal binary equality during cleanup.</summary>
    /// <param name="target">The database target used for this operation.</param>
    /// <param name="useAsync">Whether to exercise the asynchronous implementation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task VerifyBinaryKeysAsync(
        IntegrationDatabaseTarget target,
        bool useAsync,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var store = await CacheIntegrationStore
            .CreateAsync(target, cancellationToken)
            .ConfigureAwait(false);

        await store
            .ExecuteAsync(MySqlCacheSchema.GetCreateScript(store.SchemaName, store.TableName), cancellationToken)
            .ConfigureAwait(false);

        string[] keys =
        [
            "Key",
            "key",
            "key ",
            "key' OR 1=1 --",
            "key\\slash",
            "key\0",
            ((char)0xE000).ToString(),
            "\U00010000",
            new('k', MySqlCacheDatabaseOperations.MaximumKeyByteLength),
        ];

        for (var index = 0; index < keys.Length; index++)
        {
            await store
                .Cache
                .SetAsync(
                    keys[index],
                    [1],
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) },
                    cancellationToken)
                .ConfigureAwait(false);

            if (index % 2 == 0)
            {
                await store
                    .ExecuteForKeyAsync(
                        $"UPDATE {store.QualifiedTableName} SET `ExpiresAtUtc` = TIMESTAMPADD(SECOND, -1, UTC_TIMESTAMP(6)) "
                        + "WHERE `Id` = CAST(@key AS BINARY);",
                        keys[index],
                        cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        var time = new CacheManualTimeProvider();
        var logger = new CacheRecordingLogger();

        // Act
        await using var cache = store.CreateCache(time, logger);
        time.Advance(TimeSpan.FromMinutes(5));

        // Assert
        Assert.Null(
            await RunCleanupAsync(cache, useAsync, cancellationToken)
                .ConfigureAwait(false));

        for (var index = 0; index < keys.Length; index++)
        {
            Assert.Equal(
                index % 2 == 0
                    ? 0L
                    : 1L,
                await store
                    .CountKeyAsync(keys[index], cancellationToken)
                    .ConfigureAwait(false));
        }

        await store
            .ExecuteAsync(
                $"UPDATE {store.QualifiedTableName} SET `ExpiresAtUtc` = TIMESTAMPADD(SECOND, -1, UTC_TIMESTAMP(6));",
                cancellationToken)
            .ConfigureAwait(false);

        time.Advance(TimeSpan.FromMinutes(5));

        Assert.Null(
            await RunCleanupAsync(cache, useAsync, cancellationToken)
                .ConfigureAwait(false));

        foreach (var key in keys)
        {
            Assert.Equal(
                0L,
                await store
                    .CountKeyAsync(key, cancellationToken)
                    .ConfigureAwait(false));
        }

        Assert.Empty(logger.Entries);
    }

    /// <summary>Verifies cleanup scheduling through the public cache registration.</summary>
    /// <param name="target">The database target used for this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task VerifyPublicDiCleanupScheduleAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var store = await CacheIntegrationStore
            .CreateAsync(target, cancellationToken)
            .ConfigureAwait(false);

        await store
            .ExecuteAsync(MySqlCacheSchema.GetCreateScript(store.SchemaName, store.TableName), cancellationToken)
            .ConfigureAwait(false);

        await store
            .InsertExpiredEntriesAsync(1006, cancellationToken)
            .ConfigureAwait(false);

        var time = new CacheManualTimeProvider();
        var cacheConnectionString = new MySqlConnectionStringBuilder(store.ConnectionString)
        {
            Database = string.Empty,
        }.ConnectionString;

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(time);
        services.AddDistributedMySqlCache(options =>
        {
            options.ConnectionString = cacheConnectionString;

            // WHY: This expression is built and evaluated inside the method, before the using scope of the
            // captured resource ends.
            // ReSharper disable once AccessToDisposedClosure
            options.SchemaName = store.SchemaName;

            // WHY: This expression is built and evaluated inside the method, before the using scope of the
            // captured resource ends.
            // ReSharper disable once AccessToDisposedClosure
            options.TableName = store.TableName;
            options.ExpiredItemsDeletionInterval = TimeSpan.FromMinutes(5);
        });

        await using var provider = services.BuildServiceProvider();

        // Act
        var cache = provider.GetRequiredService<IBufferDistributedCache>();

        await cache
            .SetAsync(
                "live",
                [1],
                new DistributedCacheEntryOptions(),
                cancellationToken)
            .ConfigureAwait(false);

        await cache
            .SetAsync(
                "expired-0",
                [2],
                new DistributedCacheEntryOptions(),
                cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(
            1005L,
            await store
                .CountExpiredAsync(cancellationToken)
                .ConfigureAwait(false));

        time.Advance(TimeSpan.FromMinutes(5));

        // WHY: The public synchronous contract must consume the first bounded cleanup batch.
        // ReSharper disable once MethodHasAsyncOverload
        // WHY: The synchronous call is the behavior under test.
        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
        Assert.Null(cache.Get("cleanup-miss"));

        Assert.Equal(
            5L,
            await store
                .CountExpiredAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Null(
            await cache
                .GetAsync("cleanup-miss", cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal(
            0L,
            await store
                .CountExpiredAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal(
            new byte[] { 1 },
            await cache
                .GetAsync("live", cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal(
            new byte[] { 2 },
            await cache
                .GetAsync("expired-0", cancellationToken)
                .ConfigureAwait(false));
    }

    /// <summary>Verifies bounded cleanup does not remove a concurrently refreshed cache entry.</summary>
    /// <param name="target">The database target used for this operation.</param>
    /// <param name="useAsync">Whether to exercise the asynchronous implementation.</param>
    /// <param name="expiredCount">The expired count used by this operation.</param>
    /// <param name="overlappingCleanup">The overlapping cleanup used by this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task VerifyConcurrentUpsertAsync(
        IntegrationDatabaseTarget target,
        bool useAsync,
        int expiredCount,
        bool overlappingCleanup,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var store = await CacheIntegrationStore
            .CreateAsync(target, cancellationToken)
            .ConfigureAwait(false);

        await store
            .ExecuteAsync(MySqlCacheSchema.GetCreateScript(store.SchemaName, store.TableName), cancellationToken)
            .ConfigureAwait(false);

        await store
            .InsertExpiredEntriesAsync(expiredCount, cancellationToken)
            .ConfigureAwait(false);

        const string key = "expired-0";

        await PrioritizeCleanupProbeRowAsync(store, key, cancellationToken)
            .ConfigureAwait(false);

        var time = new CacheManualTimeProvider();
        var logger = new CacheRecordingLogger();
        var otherLogger = new CacheRecordingLogger();
        var connectionString = new MySqlConnectionStringBuilder(store.ConnectionString)
        {
            DefaultCommandTimeout = 10,
        }.ConnectionString;

        await using var cache = store.CreateCache(time, logger, connectionString);
        await using var otherCache = overlappingCleanup
            ? store.CreateCache(time, otherLogger, connectionString)
            : null;

        await using var writer = new MySqlConnection(connectionString);
        await using var observer = new MySqlConnection(connectionString);

        await writer
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await observer
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var transaction = await writer
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken)
            .ConfigureAwait(false);

        await using (var locked = new MySqlCommand(
            $"SELECT `Id` FROM {store.QualifiedTableName} WHERE `Id` = CAST(@key AS BINARY) FOR UPDATE;",
            writer,
            transaction))
        {
            locked.Parameters.AddWithValue("@key", key);

            Assert.NotNull(
                await locked
                    .ExecuteScalarAsync(cancellationToken)
                    .ConfigureAwait(false));
        }

        time.Advance(TimeSpan.FromMinutes(5));
        using var cancellation = new CancellationTokenSource();

        // Act
        Task pending = otherCache is null
            ? RunCleanupAsync(cache, useAsync, cancellation.Token)
            : Task.WhenAll(
                RunCleanupAsync(cache, useAsync, cancellation.Token),
                RunCleanupAsync(otherCache, useAsync, cancellation.Token));

        try
        {
            await AssertCleanupWaitsForRowAsync(
                    observer,
                    target,
                    store.TableName,
                    pending,
                    otherCache is null
                        ? 1
                        : 2,
                    cancellationToken)
                .ConfigureAwait(false);

            await AssertPrimaryRangePlanAsync(observer, store, cancellationToken)
                .ConfigureAwait(false);

            // Use the real upsert while holding its primary record; cleanup must not own the expiry entry first.
            await using var upsert = new MySqlCommand(
                new MySqlCacheSql(store.QualifiedTableName).Set,
                writer,
                transaction);

            upsert.Parameters.AddWithValue("@key", key);
            upsert.Parameters.Add("@value", MySqlDbType.LongBlob)
                .Value = new byte[] { 2 };

            upsert.Parameters.Add("@absoluteExpirationUtc", MySqlDbType.DateTime)
                .Value = DBNull.Value;

            upsert.Parameters.Add("@absoluteExpirationRelativeMicroseconds", MySqlDbType.Int64)
                .Value = 60_000_000L;

            upsert.Parameters.Add("@slidingExpirationMicroseconds", MySqlDbType.Int64)
                .Value = DBNull.Value;

            upsert.Parameters.Add("@revision", MySqlDbType.Int64)
                .Value = 42L;

            await upsert
                .ExecuteNonQueryAsync(cancellationToken)
                .ConfigureAwait(false);

            await transaction
                .CommitAsync(cancellationToken)
                .ConfigureAwait(false);

            await pending
                .WaitAsync(TimeSpan.FromSeconds(15), CancellationToken.None)
                .ConfigureAwait(false);
        }
        finally
        {
            try
            {
                await cancellation
                    .CancelAsync()
                    .ConfigureAwait(false);
            }
            finally
            {
                try
                {
                    // WHY: The scenario disposes this object explicitly; its using declaration only releases it when an
                    // earlier step fails.
                    // ReSharper disable once DisposeOnUsingVariable
                    await transaction
                        .DisposeAsync()
                        .ConfigureAwait(false);
                }
                finally
                {
                    // Observe the owned task to completion; the synchronous path is bounded by its command timeout.
                    await pending.ConfigureAwait(false);
                }
            }
        }

        // Assert
        Assert.Empty(logger.Entries);
        Assert.Empty(otherLogger.Entries);

        Assert.Equal(
            Math.Max(0, expiredCount - MySqlCacheDatabaseOperations.CleanupBatchSize),
            await store
                .CountExpiredAsync(cancellationToken)
                .ConfigureAwait(false));

        await RunCleanupAsync(otherCache ?? cache, useAsync, cancellationToken)
            .ConfigureAwait(false);

        Assert.Equal(
            0L,
            await store
                .CountExpiredAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal(
            new byte[] { 2 },
            await cache
                .GetAsync(key, cancellationToken)
                .ConfigureAwait(false));
    }

    /// <summary>Moves the locked seed ahead of the other expired entries without depending on setup duration.</summary>
    private static Task PrioritizeCleanupProbeRowAsync(
        CacheIntegrationStore store,
        string key,
        CancellationToken cancellationToken
    )
    {
        // WHY: The 1,000-key batch orders by expiry. Wall-clock-relative expiry can exclude the locked row
        // after slow setup, so derive its earlier timestamp from the seed already stored in the database.
        return store.ExecuteForKeyAsync(
            $"UPDATE {store.QualifiedTableName} SET `ExpiresAtUtc` = TIMESTAMPADD(SECOND, -2, `ExpiresAtUtc`) "
            + "WHERE `Id` = CAST(@key AS BINARY);",
            key,
            cancellationToken);
    }

    private static Task<byte[]?> RunCleanupAsync(
        MySqlDistributedCache cache,
        bool useAsync,
        CancellationToken cancellationToken
    )
    {
        return useAsync
            ? cache.GetAsync("cleanup-miss", cancellationToken)

            // WHY: The synchronous cleanup needs its own thread while the test coordinates a database lock.
            // ReSharper disable once MethodHasAsyncOverload
            : Task.Run(() => cache.Get("cleanup-miss"), CancellationToken.None);
    }

    /// <summary>Waits for cleanup to block on the expected primary-key record.</summary>
    /// <param name="observer">The observer used by this operation.</param>
    /// <param name="target">The database target used for this operation.</param>
    /// <param name="tableName">The database table to inspect.</param>
    /// <param name="pending">The pending used by this operation.</param>
    /// <param name="expectedWaiters">The expected waiters used by this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task AssertCleanupWaitsForRowAsync(
        MySqlConnection observer,
        IntegrationDatabaseTarget target,
        string tableName,
        Task pending,
        int expectedWaiters,
        CancellationToken cancellationToken
    )
    {
        // WHY: MySQL exposes live lock relationships in Performance Schema;
        // MariaDB uses the INNODB_TRX view for this test contract.

        var lockProbe = target is IntegrationDatabaseTarget.MySql84 or IntegrationDatabaseTarget.MySql97
            ? """
            SELECT COUNT(DISTINCT waits.REQUESTING_THREAD_ID)
            FROM performance_schema.data_lock_waits AS waits
            JOIN performance_schema.data_locks AS locks
                ON locks.ENGINE = waits.ENGINE
                AND locks.ENGINE_LOCK_ID = waits.REQUESTING_ENGINE_LOCK_ID
            WHERE locks.OBJECT_SCHEMA = DATABASE()
                AND locks.OBJECT_NAME = @tableName
                AND locks.LOCK_TYPE = 'RECORD';
            """
            : """
            SELECT COUNT(*) FROM information_schema.INNODB_TRX
            WHERE TRX_STATE = 'LOCK WAIT'
                AND LOCATE(@tableName, COALESCE(CONVERT(CAST(TRX_QUERY AS BINARY) USING latin1), '')) > 0
                AND UPPER(LTRIM(CONVERT(CAST(TRX_QUERY AS BINARY) USING latin1))) LIKE 'DELETE %';
            """;

        await using var command = new MySqlCommand(
            lockProbe,
            observer);

        command.Parameters.AddWithValue("@tableName", tableName);
        var timeout = Stopwatch.StartNew();

        while (timeout.Elapsed < TimeSpan.FromSeconds(15))
        {
            if (pending.IsFaulted)
            {
                await pending.ConfigureAwait(false);
            }

            Assert.False(pending.IsCompleted, "Cleanup completed before reaching the locked primary record.");

            var waiting = Convert.ToInt64(
                await command
                    .ExecuteScalarAsync(cancellationToken)
                    .ConfigureAwait(false),
                CultureInfo.InvariantCulture);

            if (waiting == expectedWaiters)
            {
                return;
            }

            // InnoDB's transaction snapshot needs more than 100 ms without a read before it can refresh.
            await Task
                .Delay(200, cancellationToken)
                .ConfigureAwait(false);
        }

        command.CommandText = MySqlNativeProcessMetadata.GetActiveStatementsCommandText(observer);

        var diagnostics = await command
            .ExecuteScalarAsync(cancellationToken)
            .ConfigureAwait(false);

        Assert.Fail(
            $"Cleanup did not enter a row-lock wait within the test deadline. Active statements: {diagnostics}");
    }

    /// <summary>Verifies cleanup deletes use the primary-key range plan.</summary>
    /// <param name="observer">The observer used by this operation.</param>
    /// <param name="store">The store used by this operation.</param>
    /// <param name="cancellationToken">The token to observe during asynchronous work.</param>
    private static async Task AssertPrimaryRangePlanAsync(
        MySqlConnection observer,
        CacheIntegrationStore store,
        CancellationToken cancellationToken
    )
    {
        var sql = new MySqlCacheSql(store.QualifiedTableName);
        List<byte[]> candidates = [];

        // WHY: Process-list SQL is not reliable here: MySQL 9.7 can reject an
        // unrelated binary statement, and Performance Schema truncates large
        // cleanup batches. Build the exact command through production SQL instead.
        await using (var select = new MySqlCommand(sql.SelectExpired, observer))
        {
            select.Parameters.Add("@batchSize", MySqlDbType.Int32)
                .Value = MySqlCacheDatabaseOperations.CleanupBatchSize;

            await using var candidateReader = await select
                .ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken)
                .ConfigureAwait(false);

            while (await candidateReader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false))
            {
                candidates.Add(candidateReader.GetFieldValue<byte[]>(0));
            }
        }

        Assert.NotEmpty(candidates);

        await using var command = new MySqlCommand { Connection = observer };
        sql.ConfigureDeleteExpiredCommand(command, candidates);
        command.CommandText = "EXPLAIN FORMAT=TRADITIONAL " + command.CommandText;

        await using var reader = await command
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        Assert.True(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal("PRIMARY", reader.GetString("key"));
        Assert.Equal("range", reader.GetString("type"));

        Assert.False(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));
    }
}
