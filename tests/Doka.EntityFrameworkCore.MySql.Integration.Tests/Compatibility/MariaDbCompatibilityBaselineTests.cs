namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies the MariaDB compatibility baseline against the supported MariaDB targets.
/// </summary>
[IntegrationDatabaseTest]
public sealed class MariaDbCompatibilityBaselineTests
{
    private const string TableName = "Phase3MariaDbEntities";

    private static readonly IntegrationDatabaseTarget[] s_mariaDbTargets =
    [
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ];

    /// <summary>Returns one independently reported case per selected MariaDB engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedMariaDbTargets => s_mariaDbTargets
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies the detected server reports the approved MariaDB capability profile.</summary>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(SelectedMariaDbTargets))]
    public Task Detected_server_reports_the_mariadb_capability_profile(
        string targetName
    ) => WithBaselineTableAsync(targetName, VerifyDetectedProfileAsync, CancellationToken.None);

    /// <summary>Verifies rolling back to a savepoint keeps only the rows written before it.</summary>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(SelectedMariaDbTargets))]
    public Task Rollback_to_savepoint_keeps_only_rows_written_before_it(
        string targetName
    ) => WithBaselineTableAsync(targetName, VerifySavepointRollbackAsync, CancellationToken.None);

    /// <summary>Verifies the JSON payload column is stored as binary-collated long text.</summary>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(SelectedMariaDbTargets))]
    public Task Json_payload_column_is_stored_as_binary_collated_long_text(
        string targetName
    ) => WithBaselineTableAsync(targetName, VerifyPayloadColumnAsync, CancellationToken.None);

    private static async Task WithBaselineTableAsync(
        string targetName,
        Func<BaselineDatabase, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);

        await ResetDatabaseObjectsAsync(connectionString, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await using var connection = new MySqlConnection(connectionString);
            await connection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            await scenario(
                    new BaselineDatabase(connection, connectionString, GetBaselineVersion(target)),
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await ResetDatabaseObjectsAsync(connectionString, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static Version GetBaselineVersion(
        IntegrationDatabaseTarget target
    ) => target switch
    {
        IntegrationDatabaseTarget.MariaDb1011 => new Version(10, 11, 0),
        IntegrationDatabaseTarget.MariaDb114 => new Version(11, 4, 0),
        IntegrationDatabaseTarget.MariaDb118 => new Version(11, 8, 0),
        IntegrationDatabaseTarget.MariaDb123 => new Version(12, 3, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null),
    };

    private static Task VerifyDetectedProfileAsync(
        BaselineDatabase database,
        CancellationToken cancellationToken
    )
    {
        // WHY: Detection reads the open connection synchronously; the token only guards entry.
        cancellationToken.ThrowIfCancellationRequested();

        // Act
        var detectedServerVersion = MySqlServerVersion.AutoDetect(database.Connection);

        // Assert
        Assert.True(detectedServerVersion.IsMariaDb);
        Assert.Equal(database.BaselineVersion.Major, detectedServerVersion.Version.Major);
        Assert.Equal(database.BaselineVersion.Minor, detectedServerVersion.Version.Minor);
        Assert.True(detectedServerVersion.Profile.Supports(ProviderCapability.Savepoints));
        Assert.Equal(
            ProviderSupportStatus.Native,
            detectedServerVersion.Profile.GetSupport(ProviderCapability.ReturningClause));

        Assert.Equal(
            ProviderSupportStatus.Emulated,
            detectedServerVersion.Profile.GetSupport(ProviderCapability.JsonColumns));

        return Task.CompletedTask;
    }

    private static async Task VerifySavepointRollbackAsync(
        BaselineDatabase database,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new MariaDbCompatibilityContext(
            CreateOptions(database.ConnectionString, database.BaselineVersion));

        await using var verificationContext = new MariaDbCompatibilityContext(
            CreateOptions(database.ConnectionString, database.BaselineVersion));

        var strategy = context.Database.CreateExecutionStrategy();
        var supportsSavepoints = false;

        // Act
        // WHY: The savepoint, the write after it and the rollback to it belong to
        // one transaction; only together do they show which rows survive.
        await strategy
            .ExecuteAsync(
                async executionCancellationToken =>
                {
                    // WHY: This expression is built and evaluated inside the method, before the using scope of the
                    // captured resource ends.
                    // ReSharper disable once AccessToDisposedClosure
                    await using var transaction = await context
                        .Database
                        .BeginTransactionAsync(executionCancellationToken)
                        .ConfigureAwait(false);

                    supportsSavepoints = transaction.SupportsSavepoints;

                    // WHY: This expression is built and evaluated inside the method, before the using scope of the
                    // captured resource ends.
                    // ReSharper disable once AccessToDisposedClosure
                    context.Entities.Add(
                        new MariaDbEntity
                        {
                            Name = "before-savepoint",
                            Payload = """{"kind":"alpha","items":[1,2]}""",
                        });

                    // WHY: This expression is built and evaluated inside the method, before the using scope of the
                    // captured resource ends.
                    // ReSharper disable once AccessToDisposedClosure
                    await context
                        .SaveChangesAsync(executionCancellationToken)
                        .ConfigureAwait(false);

                    await transaction
                        .CreateSavepointAsync(
                            "before-second-row",
                            executionCancellationToken)
                        .ConfigureAwait(false);

                    // WHY: This expression is built and evaluated inside the method, before the using scope of the
                    // captured resource ends.
                    // ReSharper disable once AccessToDisposedClosure
                    context.Entities.Add(
                        new MariaDbEntity
                        {
                            Name = "after-savepoint",
                            Payload = """{"kind":"beta","items":[1,2,3]}""",
                        });

                    // WHY: This expression is built and evaluated inside the method, before the using scope of the
                    // captured resource ends.
                    // ReSharper disable once AccessToDisposedClosure
                    await context
                        .SaveChangesAsync(executionCancellationToken)
                        .ConfigureAwait(false);

                    await transaction
                        .RollbackToSavepointAsync(
                            "before-second-row",
                            executionCancellationToken)
                        .ConfigureAwait(false);

                    await transaction
                        .CommitAsync(executionCancellationToken)
                        .ConfigureAwait(false);
                },
                cancellationToken)
            .ConfigureAwait(false);

        var entities = await verificationContext
            .Entities
            .OrderBy(candidate => candidate.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(supportsSavepoints);

        var entity = Assert.Single(entities);

        Assert.Equal("before-savepoint", entity.Name);
        Assert.Equal("alpha", entity.VirtualKind);
        Assert.Equal(2, entity.StoredCount);
    }

    private static async Task VerifyPayloadColumnAsync(
        BaselineDatabase database,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var metadataCommand = database.Connection.CreateCommand();
        metadataCommand.CommandText = """
        SELECT DATA_TYPE, COLLATION_NAME
        FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = @tableName
          AND COLUMN_NAME = 'Payload';
        """;

        var tableNameParameter = metadataCommand.CreateParameter();
        tableNameParameter.ParameterName = "@tableName";
        tableNameParameter.Value = TableName;
        metadataCommand.Parameters.Add(tableNameParameter);

        // Act
        await using var reader = await metadataCommand
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal("longtext", reader.GetString(0));
        Assert.Equal("utf8mb4_bin", reader.GetString(1));
    }

    private static DbContextOptions<MariaDbCompatibilityContext> CreateOptions(
        string connectionString,
        Version mariaDbVersion
    )
    {
        var builder = IntegrationTestDbContextOptions.Create<MariaDbCompatibilityContext>();

        builder.UseMySql(
            connectionString,
            MySqlServerVersion.MariaDb(mariaDbVersion),
            options => options.EnableRetryOnFailure(maxRetryCount: 2, maxRetryDelay: TimeSpan.FromMilliseconds(1)));

        return builder.Options;
    }

    private static async Task ResetDatabaseObjectsAsync(
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await IntegrationDatabaseUtilities
            .EnsureDatabaseExistsAsync(connectionString, cancellationToken)
            .ConfigureAwait(false);

        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            DROP TABLE IF EXISTS `{TableName}`;
            CREATE TABLE `{TableName}` (
                `Id` int NOT NULL AUTO_INCREMENT,
                `Name` longtext NOT NULL,
                `Payload` longtext COLLATE utf8mb4_bin NOT NULL CHECK (JSON_VALID(`Payload`)),
                `VirtualKind` varchar(64) GENERATED ALWAYS AS (JSON_UNQUOTE(JSON_EXTRACT(`Payload`, '$.kind'))) VIRTUAL,
                `StoredCount` int GENERATED ALWAYS AS (JSON_LENGTH(`Payload`)) STORED,
                CONSTRAINT `PK_{TableName}` PRIMARY KEY (`Id`)
            ) CHARACTER SET utf8mb4;
            """;

        await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private sealed record BaselineDatabase(
        MySqlConnection Connection,
        string ConnectionString,
        Version BaselineVersion
    );

    private sealed class MariaDbCompatibilityContext : DbContext
    {
        public MariaDbCompatibilityContext(
            DbContextOptions<MariaDbCompatibilityContext> options
        ) : base(options) { }

        public DbSet<MariaDbEntity> Entities => Set<MariaDbEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<MariaDbEntity>(entity =>
            {
                entity.ToTable(TableName);
                entity.HasKey(candidate => candidate.Id);
                entity
                    .Property(candidate => candidate.Id)
                    .UseMySqlAutoIncrementColumn();

                entity.Property(candidate => candidate.Name);
                entity
                    .Property(candidate => candidate.Payload)
                    .HasColumnType("json");

                entity
                    .Property(candidate => candidate.VirtualKind)
                    .HasColumnType("varchar(64)")
                    .HasComputedColumnSql("JSON_UNQUOTE(JSON_EXTRACT(`Payload`, '$.kind'))", stored: false);

                entity
                    .Property(candidate => candidate.StoredCount)
                    .HasColumnType("int")
                    .HasComputedColumnSql("JSON_LENGTH(`Payload`)", stored: true);
            });
        }
    }

    private sealed class MariaDbEntity
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public string Payload { get; init; } = string.Empty;

        public string VirtualKind { get; init; } = string.Empty;

        public int StoredCount { get; init; }
    }
}
