namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlComprehensiveCoverageTests
{
    // ======================================================================
    // -- Idempotent Migration Script on Live DB --
    // ======================================================================

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task Idempotent_migration_script_executes_on_mysql84()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MySql84);
        await using var context = new SimpleParityContext(
            CreateOptions<SimpleParityContext>(connectionString, MySqlServerVersion.MySql(new Version(8, 4, 0))));

        var historyRepository = context.GetService<IHistoryRepository>();

        // Generate idempotent script parts.
        var begin = historyRepository.GetBeginIfNotExistsScript("20260410_TestMigration");
        var end = historyRepository.GetEndIfScript();
        var body = "        SELECT 1;\n";
        var fullScript = begin + body + end;

        // DELIMITER belongs to the MySQL and MariaDB command-line clients. ADO.NET sends
        // the routine definition directly to the server, so this probe removes only the
        // client-side framing while preserving the generated routine and condition body.
        var directCommandText = fullScript
            .Replace("DELIMITER //\n", string.Empty, StringComparison.Ordinal)
            .Replace("END //\nDELIMITER ;", "END;", StringComparison.Ordinal);

        // Ensure history table exists.
        // Safe: SQL emitted by IHistoryRepository.GetCreateIfNotExistsScript().
        await context.Database.ExecuteSqlRawAsync(historyRepository.GetCreateIfNotExistsScript());

        try
        {
            // Act
            // WHY: Re-execution is the operation under test for this idempotency contract.
            // Safe: directCommandText is composed from IHistoryRepository's helpers around a literal body.
            var exception = await Record.ExceptionAsync(async () =>
            {
                await context.Database.ExecuteSqlRawAsync(directCommandText);
                await context.Database.ExecuteSqlRawAsync(directCommandText);
            });

            // Assert
            Assert.Null(exception);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `__EFMigrationsHistory`;");
            await context.Database.ExecuteSqlRawAsync("DROP PROCEDURE IF EXISTS `__ef_apply_migration`;");
        }
    }

    // ======================================================================
    // -- EnsureCreated / EnsureDeleted Round-Trip --
    // ======================================================================

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task EnsureCreated_and_EnsureDeleted_roundtrip_on_mysql84() => await RunEnsureCreatedDeletedTest(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public async Task EnsureCreated_and_EnsureDeleted_roundtrip_on_mysql97() => await RunEnsureCreatedDeletedTest(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public async Task EnsureCreated_and_EnsureDeleted_roundtrip_on_mariadb1011() => await RunEnsureCreatedDeletedTest(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public async Task EnsureCreated_and_EnsureDeleted_roundtrip_on_mariadb118() => await RunEnsureCreatedDeletedTest(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public async Task EnsureCreated_and_EnsureDeleted_roundtrip_on_mariadb123() => await RunEnsureCreatedDeletedTest(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    /// <summary>Runs the ensure created deleted test integration scenario.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task RunEnsureCreatedDeletedTest(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var baseConnectionString = IntegrationTestEnvironment.GetConnectionString(target);
        var testDbName = $"ensure_test_{Guid.NewGuid():N}"[..30];
        var testConnectionString = ReplaceDatabase(baseConnectionString, testDbName);
        var serverVersion = GetServerVersion(target);

        // Pre-cleanup.
        await DropDatabaseIfExistsAsync(baseConnectionString, testDbName, cancellationToken);

        try
        {
            await using var context =
                new SimpleParityContext(CreateOptions<SimpleParityContext>(testConnectionString, serverVersion));

            // Act
            // WHY: The row proves that creation worked before the same database is deleted.
            var created = await context.Database.EnsureCreatedAsync(cancellationToken: cancellationToken);

            // Insert data to verify tables work.
            context.Items.Add(new SimpleItem { Name = "Test" });
            await context.SaveChangesAsync(cancellationToken: cancellationToken);

            var rowCount = await context.Items.CountAsync(cancellationToken: cancellationToken);

            // EnsureDeleted drops the DB.
            var deleted = await context.Database.EnsureDeletedAsync(cancellationToken: cancellationToken);

            // Assert
            Assert.True(created);
            Assert.Equal(1, rowCount);
            Assert.True(deleted);
        }
        finally
        {
            await DropDatabaseIfExistsAsync(baseConnectionString, testDbName, CancellationToken.None);
        }
    }
}
