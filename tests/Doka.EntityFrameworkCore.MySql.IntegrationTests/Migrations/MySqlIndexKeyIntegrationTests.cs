namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

/// <summary>
/// Verifies index-width safety and provider-owned prefix evolution.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "MigrationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed partial class MySqlIndexKeyIntegrationTests
{
    /// <summary>Identifies independent physical-index migration contracts.</summary>
    public enum IndexKeyScenario
    {
        /// <summary>Rejects a key exceeding the server limit without advancing history.</summary>
        Overlong,

        /// <summary>Preserves the complete indexed value at the byte boundary.</summary>
        Boundary,

        /// <summary>Rebuilds an existing prefix while preserving rows.</summary>
        PrefixEvolution,
    }

    /// <summary>
    /// Verifies my sql84 validates index key contracts.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MySql84 })]
    [InlineData(IndexKeyScenario.Overlong)]
    [InlineData(IndexKeyScenario.Boundary)]
    [InlineData(IndexKeyScenario.PrefixEvolution)]
    public Task MySql84_validates_index_key_contracts(
        IndexKeyScenario scenario
    ) => RunIndexKeyScenarioAsync(IntegrationDatabaseTarget.MySql84, scenario, CancellationToken.None);

    /// <summary>
    /// Verifies my sql97 validates index key contracts.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MySql97 })]
    [InlineData(IndexKeyScenario.Overlong)]
    [InlineData(IndexKeyScenario.Boundary)]
    [InlineData(IndexKeyScenario.PrefixEvolution)]
    public Task MySql97_validates_index_key_contracts(
        IndexKeyScenario scenario
    ) => RunIndexKeyScenarioAsync(IntegrationDatabaseTarget.MySql97, scenario, CancellationToken.None);

    /// <summary>
    /// Verifies maria db1011 validates index key contracts.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb1011 })]
    [InlineData(IndexKeyScenario.Overlong)]
    [InlineData(IndexKeyScenario.Boundary)]
    [InlineData(IndexKeyScenario.PrefixEvolution)]
    public Task MariaDb1011_validates_index_key_contracts(
        IndexKeyScenario scenario
    ) => RunIndexKeyScenarioAsync(IntegrationDatabaseTarget.MariaDb1011, scenario, CancellationToken.None);

    /// <summary>
    /// Verifies maria db114 validates index key contracts.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb114 })]
    [InlineData(IndexKeyScenario.Overlong)]
    [InlineData(IndexKeyScenario.Boundary)]
    [InlineData(IndexKeyScenario.PrefixEvolution)]
    public Task MariaDb114_validates_index_key_contracts(
        IndexKeyScenario scenario
    ) => RunIndexKeyScenarioAsync(IntegrationDatabaseTarget.MariaDb114, scenario, CancellationToken.None);

    /// <summary>
    /// Verifies maria db118 validates index key contracts.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb118 })]
    [InlineData(IndexKeyScenario.Overlong)]
    [InlineData(IndexKeyScenario.Boundary)]
    [InlineData(IndexKeyScenario.PrefixEvolution)]
    public Task MariaDb118_validates_index_key_contracts(
        IndexKeyScenario scenario
    ) => RunIndexKeyScenarioAsync(IntegrationDatabaseTarget.MariaDb118, scenario, CancellationToken.None);

    /// <summary>
    /// Verifies maria db123 validates index key contracts.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb123 })]
    [InlineData(IndexKeyScenario.Overlong)]
    [InlineData(IndexKeyScenario.Boundary)]
    [InlineData(IndexKeyScenario.PrefixEvolution)]
    public Task MariaDb123_validates_index_key_contracts(
        IndexKeyScenario scenario
    ) => RunIndexKeyScenarioAsync(IntegrationDatabaseTarget.MariaDb123, scenario, CancellationToken.None);

    /// <summary>
    /// Verifies maria db118 sync migration rejects silent index shortening.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task MariaDb118_sync_migration_rejects_silent_index_shortening() => VerifySyncWarningContractAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    /// <summary>
    /// Verifies index key contract for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="target">The database target used by the test.</param>
    /// <param name="scenario">The scenario.</param>
    private static async Task RunIndexKeyScenarioAsync(
        IntegrationDatabaseTarget target,
        IndexKeyScenario scenario,
        CancellationToken cancellationToken
    )
    {
        var connectionStringBuilder = new MySqlConnectionStringBuilder(
            IntegrationTestEnvironment.GetConnectionString(target))
        {
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
        };

        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);

        await using var connection = new MySqlConnection(connectionStringBuilder.ConnectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await CleanupAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await (scenario switch
            {
                IndexKeyScenario.Overlong =>
                    VerifyOverlongMigrationFailsWithoutHistoryAsync(connection, serverVersion, cancellationToken),
                IndexKeyScenario.Boundary =>
                    VerifyBoundaryMigrationPreservesFullIndexAsync(connection, serverVersion, cancellationToken),
                IndexKeyScenario.PrefixEvolution =>
                    VerifyPrefixLengthEvolutionAsync(connection, serverVersion, cancellationToken),
                _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, null),
            }).ConfigureAwait(false);
        }
        finally
        {
            await CleanupAsync(connection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Verifies sync warning contract for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="target">The database target used by the test.</param>
    private static async Task VerifySyncWarningContractAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionStringBuilder = new MySqlConnectionStringBuilder(
            IntegrationTestEnvironment.GetConnectionString(target))
        {
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
        };

        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);

        await using var connection = new MySqlConnection(connectionStringBuilder.ConnectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await CleanupAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await using var context = new OverlongIndexMigrationContext(
                CreateOptions<OverlongIndexMigrationContext>(
                    connection,
                    serverVersion,
                    IndexKeyMigrationContract.OverlongHistoryTable));

            // Act
            // WHY: This case exercises the synchronous migration warning path independently of MigrateAsync.
            // ReSharper disable once MethodHasAsyncOverload
            var exception = Assert.Throws<InvalidOperationException>(context.Database.Migrate);

            // Assert
            Assert.Contains("server code 1071", exception.Message, StringComparison.Ordinal);
            Assert.Empty(await context.Database.GetAppliedMigrationsAsync(CancellationToken.None));
            Assert.Equal(
                768L,
                await ReadIndexPrefixLengthAsync(
                        connection,
                        IndexKeyMigrationContract.OverlongTable,
                        IndexKeyMigrationContract.OverlongIndex,
                        cancellationToken)
                    .ConfigureAwait(false));
        }
        finally
        {
            await CleanupAsync(connection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Verifies overlong migration fails without history for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="serverVersion">The configured database server version.</param>
    private static async Task VerifyOverlongMigrationFailsWithoutHistoryAsync(
        MySqlConnection connection,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new OverlongIndexMigrationContext(
            CreateOptions<OverlongIndexMigrationContext>(
                connection,
                serverVersion,
                IndexKeyMigrationContract.OverlongHistoryTable));

        // Act
        var exception = await Record.ExceptionAsync(() =>
            context.Database.MigrateAsync(cancellationToken));

        // Assert
        Assert.NotNull(exception);
        if (serverVersion.IsMariaDb)
        {
            var invalidOperation = Assert.IsType<InvalidOperationException>(exception);

            Assert.Contains("server code 1071", invalidOperation.Message, StringComparison.Ordinal);
            Assert.Equal(
                768L,
                await ReadIndexPrefixLengthAsync(
                        connection,
                        IndexKeyMigrationContract.OverlongTable,
                        IndexKeyMigrationContract.OverlongIndex,
                        cancellationToken)
                    .ConfigureAwait(false));
        }
        else
        {
            var mySqlException = Assert.IsType<MySqlException>(exception);

            Assert.Equal((int)MySqlErrorCode.TooLongKey, mySqlException.Number);
        }

        Assert.Empty(
            await context
                .Database
                .GetAppliedMigrationsAsync(cancellationToken)
                .ConfigureAwait(false));
    }

    /// <summary>
    /// Verifies boundary migration preserves full index for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="serverVersion">The configured database server version.</param>
    private static async Task VerifyBoundaryMigrationPreservesFullIndexAsync(
        MySqlConnection connection,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new BoundaryIndexMigrationContext(
            CreateOptions<BoundaryIndexMigrationContext>(
                connection,
                serverVersion,
                IndexKeyMigrationContract.BoundaryHistoryTable));

        // Act
        await context
            .Database
            .MigrateAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(
            [IndexKeyMigrationContract.BoundaryMigration],
            await context
                .Database
                .GetAppliedMigrationsAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Null(
            await ReadIndexPrefixLengthAsync(
                    connection,
                    IndexKeyMigrationContract.BoundaryTable,
                    IndexKeyMigrationContract.BoundaryIndex,
                    cancellationToken)
                .ConfigureAwait(false));
    }

    /// <summary>
    /// Verifies prefix length evolution for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="serverVersion">The configured database server version.</param>
    private static async Task VerifyPrefixLengthEvolutionAsync(
        MySqlConnection connection,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using (var setup = connection.CreateCommand())
        {
            setup.CommandText = $"CREATE TABLE `{IndexKeyMigrationContract.EvolutionTable}` ("
                + "`Id` int NOT NULL, `TenantId` int NOT NULL, `Code` varchar(96) NOT NULL, "
                + "PRIMARY KEY (`Id`), "
                + $"INDEX `{IndexKeyMigrationContract.EvolutionIndex}` (`TenantId`, `Code`(24))); "
                + $"INSERT INTO `{IndexKeyMigrationContract.EvolutionTable}` (`Id`, `TenantId`, `Code`) "
                + "VALUES (1, 7, 'preserved');";

            _ = await setup
                .ExecuteNonQueryAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        await using var source = new SourceIndexPrefixIntegrationContext(
            CreateOptions<SourceIndexPrefixIntegrationContext>(
                connection,
                serverVersion,
                IndexKeyMigrationContract.EvolutionHistoryTable));

        await using var target = new TargetIndexPrefixIntegrationContext(
            CreateOptions<TargetIndexPrefixIntegrationContext>(
                connection,
                serverVersion,
                IndexKeyMigrationContract.EvolutionHistoryTable));

        var sourceModel = source.GetService<IDesignTimeModel>()
            .Model;

        var targetModel = target.GetService<IDesignTimeModel>()
            .Model;

        var differ = target.GetService<IMigrationsModelDiffer>();

        // Act
        var hasDifferences = differ.HasDifferences(sourceModel.GetRelationalModel(), targetModel.GetRelationalModel());
        var operations = differ.GetDifferences(
            sourceModel.GetRelationalModel(),
            targetModel.GetRelationalModel());

        var generator = target.GetService<IMigrationsSqlGenerator>();
        var relationalConnection = target.GetService<IRelationalConnection>();

        foreach (var command in generator.Generate(operations, targetModel))
        {
            _ = await command
                .ExecuteNonQueryAsync(relationalConnection, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }

        var physicalPrefixLength = await ReadIndexPrefixLengthAsync(
                connection,
                IndexKeyMigrationContract.EvolutionTable,
                IndexKeyMigrationContract.EvolutionIndex,
                cancellationToken,
                "Code")
            .ConfigureAwait(false);

        await using var verify = connection.CreateCommand();
        verify.CommandText = $"SELECT COUNT(*) FROM `{IndexKeyMigrationContract.EvolutionTable}` "
            + "WHERE `Id` = 1 AND `TenantId` = 7 AND `Code` = 'preserved';";

        var preservedRows = Convert.ToInt64(
            await verify
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false),
            CultureInfo.InvariantCulture);

        // Assert
        Assert.True(hasDifferences);
        var drop = Assert.Single(operations.OfType<DropIndexOperation>());
        var create = Assert.Single(operations.OfType<CreateIndexOperation>());

        Assert.Equal(IndexKeyMigrationContract.EvolutionIndex, drop.Name);
        Assert.Equal(
            [0, 48],
            create.GetMySqlMigrationMetadata()
                .IndexPrefixLengths);

        Assert.Equal(48, physicalPrefixLength);
        Assert.Equal(1L, preservedRows);
    }

    private static DbContextOptions<TContext> CreateOptions<TContext>(
        MySqlConnection connection,
        MySqlServerVersion serverVersion,
        string historyTable
    )
        where TContext : DbContext
    {
        return IntegrationTestDbContextOptions
            .Create<TContext>()
            .UseMySql(
                connection,
                serverVersion,
                options => options
                    .MigrationsAssembly(typeof(MySqlIndexKeyIntegrationTests).Assembly.FullName!)
                    .MigrationsHistoryTable(historyTable))
            .Options;
    }

    /// <summary>
    /// Reads index prefix length for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="table">The table.</param>
    /// <param name="index">The index.</param>
    /// <param name="column">The column.</param>
    private static async Task<long?> ReadIndexPrefixLengthAsync(
        MySqlConnection connection,
        string table,
        string index,
        CancellationToken cancellationToken,
        string? column = null
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT `SUB_PART` FROM information_schema.STATISTICS "
            + "WHERE `TABLE_SCHEMA` = DATABASE() AND `TABLE_NAME` = @table AND `INDEX_NAME` = @index "
            + "AND (@column IS NULL OR `COLUMN_NAME` = @column) ORDER BY `SEQ_IN_INDEX`;";

        command.Parameters.AddWithValue("@table", table);
        command.Parameters.AddWithValue("@index", index);
        command.Parameters.AddWithValue("@column", column);

        await using var reader = await command
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        Assert.True(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        return await reader
            .IsDBNullAsync(0, cancellationToken)
            .ConfigureAwait(false)
            ? null
            : reader.GetInt64(0);
    }

    /// <summary>
    /// Removes the test objects while observing the supplied token.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    private static async Task CleanupAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP TABLE IF EXISTS `{IndexKeyMigrationContract.OverlongTable}`; "
            + $"DROP TABLE IF EXISTS `{IndexKeyMigrationContract.BoundaryTable}`; "
            + $"DROP TABLE IF EXISTS `{IndexKeyMigrationContract.EvolutionTable}`; "
            + $"DROP TABLE IF EXISTS `{IndexKeyMigrationContract.OverlongHistoryTable}`; "
            + $"DROP TABLE IF EXISTS `{IndexKeyMigrationContract.BoundaryHistoryTable}`; "
            + $"DROP TABLE IF EXISTS `{IndexKeyMigrationContract.EvolutionHistoryTable}`;";

        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
