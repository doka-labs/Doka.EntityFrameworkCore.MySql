namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies that EF Core runtime connection-string overrides remain authoritative
/// for server-level provider operations such as database creation.
/// </summary>
[IntegrationDatabaseTest]
public sealed class ConnectionStringOverrideTests
{
    /// <summary>
    /// Verifies the EF tooling connection override contract on MySQL 8.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Database_creator_honors_connection_override_on_mysql84() => VerifyConnectionOverrideAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    /// <summary>
    /// Verifies the EF tooling connection override contract on MySQL 9.7.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Database_creator_honors_connection_override_on_mysql97() => VerifyConnectionOverrideAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    /// <summary>
    /// Verifies the EF tooling connection override contract on MariaDB 10.11.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Database_creator_honors_connection_override_on_mariadb1011() => VerifyConnectionOverrideAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    /// <summary>
    /// Verifies the EF tooling connection override contract on MariaDB 11.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Database_creator_honors_connection_override_on_mariadb114() => VerifyConnectionOverrideAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    /// <summary>
    /// Verifies the EF tooling connection override contract on MariaDB 11.8.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Database_creator_honors_connection_override_on_mariadb118() => VerifyConnectionOverrideAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    /// <summary>
    /// Verifies the EF tooling connection override contract on MariaDB 12.3.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Database_creator_honors_connection_override_on_mariadb123() => VerifyConnectionOverrideAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    private static async Task VerifyConnectionOverrideAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var baseConnectionString = IntegrationTestEnvironment.GetConnectionString(target);
        var databaseName = $"doka_connection_override_{Guid.NewGuid():N}"[..48];
        var overriddenConnectionString = IntegrationDatabaseUtilities.BuildConnectionString(
            baseConnectionString,
            databaseName);

        var serverVersion = MySqlServerVersion.Parse(
            IntegrationTestEnvironment.CreateRequest(target)
                .ServerVersionToken);

        try
        {
            await using var context = new ConnectionOverrideContext(
                IntegrationTestDbContextOptions
                    .Create<ConnectionOverrideContext>()
                    .UseMySql(baseConnectionString, serverVersion)
                    .Options);

            context.Database.SetConnectionString(overriddenConnectionString);

            var databaseCreator = context.GetService<IRelationalDatabaseCreator>();

            // Act
            // WHY: Existence, creation and the selected server database must all
            // observe the same EF tooling override throughout this lifecycle.
            var existedBefore = await databaseCreator
                .ExistsAsync(cancellationToken)
                .ConfigureAwait(false);

            await databaseCreator
                .CreateAsync(cancellationToken)
                .ConfigureAwait(false);

            var existsAfter = await databaseCreator
                .ExistsAsync(cancellationToken)
                .ConfigureAwait(false);

            await context
                .Database
                .OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);

            string? selectedDatabase;

            try
            {
                await using var command = context
                    .Database
                    .GetDbConnection()
                    .CreateCommand();

                command.CommandText = "SELECT DATABASE();";

                selectedDatabase = Convert.ToString(
                    await command
                        .ExecuteScalarAsync(cancellationToken)
                        .ConfigureAwait(false),
                    CultureInfo.InvariantCulture);
            }
            finally
            {
                await context
                    .Database
                    .CloseConnectionAsync()
                    .ConfigureAwait(false);
            }

            // Assert
            Assert.False(existedBefore);
            Assert.True(existsAfter);
            Assert.Equal(databaseName, selectedDatabase);
        }
        finally
        {
            await IntegrationDatabaseUtilities
                .DropDatabaseAsync(overriddenConnectionString)
                .ConfigureAwait(false);
        }
    }

    private sealed class ConnectionOverrideContext : DbContext
    {
        public ConnectionOverrideContext(
            DbContextOptions<ConnectionOverrideContext> options
        ) : base(options) { }
    }
}
