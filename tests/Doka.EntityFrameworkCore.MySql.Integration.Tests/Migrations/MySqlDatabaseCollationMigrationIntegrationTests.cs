namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies database-default collation migrations against every supported server.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "MigrationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed class MySqlDatabaseCollationMigrationIntegrationTests
{
    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies a charset-only database change cannot satisfy a brownfield foreign key.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Charset_only_database_change_cannot_satisfy_a_brownfield_foreign_key(
        string targetName
    ) => WithCollationDatabaseAsync(
        targetName,
        migrated: false,
        VerifyCharsetOnlyChangeIsRejectedAsync,
        CancellationToken.None);

    /// <summary>Verifies complete database options migrate the database, table and column collations.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Complete_database_options_migrate_database_table_and_column_collations(
        string targetName
    ) => WithCollationDatabaseAsync(
        targetName,
        migrated: false,
        VerifyCompleteOptionsMigrateAsync,
        CancellationToken.None);

    /// <summary>Verifies migrating an already migrated database applies nothing further.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Repeated_migration_applies_nothing_further(
        string targetName
    ) => WithCollationDatabaseAsync(
        targetName,
        migrated: true,
        VerifyRepeatedMigrationAsync,
        CancellationToken.None);

    /// <summary>Verifies an explicit table default changes the table without converting its columns.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Explicit_table_default_does_not_convert_columns(
        string targetName
    ) => WithCollationDatabaseAsync(
        targetName,
        migrated: true,
        VerifyExplicitTableDefaultAsync,
        CancellationToken.None);

    /// <summary>Verifies resetting a table to the database default does not convert its columns.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Reset_to_the_database_default_does_not_convert_columns(
        string targetName
    ) => WithCollationDatabaseAsync(
        targetName,
        migrated: true,
        VerifyResetToDatabaseDefaultAsync,
        CancellationToken.None);

    /// <summary>Verifies a foreign key with an incompatible column collation is rejected.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Foreign_key_with_an_incompatible_column_collation_is_rejected(
        string targetName
    ) => WithCollationDatabaseAsync(
        targetName,
        migrated: true,
        VerifyIncompatibleForeignKeyIsRejectedAsync,
        CancellationToken.None);

    private static async Task WithCollationDatabaseAsync(
        string targetName,
        bool migrated,
        Func<MySqlConnection, IntegrationDatabaseTarget, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
        var databaseName = $"DokaCollation_{Guid.NewGuid():N}";
        var adminConnectionString = new MySqlConnectionStringBuilder(
            IntegrationTestEnvironment.GetConnectionString(target))
        {
            Database = string.Empty,
            Pooling = false,
        }.ConnectionString;

        await using var adminConnection = new MySqlConnection(adminConnectionString);
        await adminConnection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await ExecuteNonQueryAsync(
                adminConnection,
                $"CREATE DATABASE `{databaseName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_bin;",
                cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var databaseConnectionString = new MySqlConnectionStringBuilder(adminConnectionString)
            {
                Database = databaseName,
                GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
            }.ConnectionString;

            await using var connection = new MySqlConnection(databaseConnectionString);
            await connection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            await CreateExistingPrincipalAsync(connection, cancellationToken)
                .ConfigureAwait(false);

            if (migrated)
            {
                await using var context = CreateMigrationContext(connection, target);

                await context
                    .GetService<IMigrator>()
                    .MigrateAsync(cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }

            await scenario(connection, target, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            await ExecuteNonQueryAsync(
                    adminConnection,
                    $"DROP DATABASE IF EXISTS `{databaseName}`;",
                    CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static DatabaseCollationMigrationContext CreateMigrationContext(
        MySqlConnection connection,
        IntegrationDatabaseTarget target
    ) => new(
        CreateOptions<DatabaseCollationMigrationContext>(
            connection,
            target,
            DatabaseCollationMigrationContract.HistoryTable));

    private static async Task VerifyCharsetOnlyChangeIsRejectedAsync(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new IncompleteDatabaseCollationMigrationContext(
            CreateOptions<IncompleteDatabaseCollationMigrationContext>(
                connection,
                target,
                DatabaseCollationMigrationContract.IncompleteHistoryTable));

        var migrator = context.GetService<IMigrator>();

        // Act
        var failure = await Record
            .ExceptionAsync(() => migrator.MigrateAsync(cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        var appliedMigrations = await context
            .Database
            .GetAppliedMigrationsAsync(cancellationToken)
            .ConfigureAwait(false);

        var databaseCollation = await ReadDatabaseCollationAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        var exception = Assert.IsType<MySqlException>(failure);

        Assert.Equal(GetExpectedForeignKeyDefinitionError(target), exception.Number);
        Assert.Empty(appliedMigrations);
        Assert.NotEqual(
            DatabaseCollationMigrationContract.RequiredCollation,
            databaseCollation);

        Assert.NotEqual(DatabaseCollationMigrationContract.InitialCollation, databaseCollation);
    }

    private static async Task VerifyCompleteOptionsMigrateAsync(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = CreateMigrationContext(connection, target);
        var migrator = context.GetService<IMigrator>();
        var initiallyApplied = await context
            .Database
            .GetAppliedMigrationsAsync(cancellationToken)
            .ConfigureAwait(false);

        // Act
        await migrator
            .MigrateAsync(cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var databaseCollation = await ReadDatabaseCollationAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        var tableCollation = await ReadTableCollationAsync(
                connection,
                DatabaseCollationMigrationContract.DependentTable,
                cancellationToken)
            .ConfigureAwait(false);

        var columnCollation = await ReadColumnCollationAsync(
                connection,
                DatabaseCollationMigrationContract.DependentTable,
                "PrincipalId",
                cancellationToken)
            .ConfigureAwait(false);

        var appliedMigrations = await context
            .Database
            .GetAppliedMigrationsAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Empty(initiallyApplied);
        Assert.Equal(DatabaseCollationMigrationContract.RequiredCollation, databaseCollation);
        Assert.Equal(DatabaseCollationMigrationContract.RequiredCollation, tableCollation);
        Assert.Equal(DatabaseCollationMigrationContract.RequiredCollation, columnCollation);
        Assert.Equal([DatabaseCollationMigrationContract.MigrationId], appliedMigrations);
    }

    private static async Task VerifyRepeatedMigrationAsync(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = CreateMigrationContext(connection, target);
        var migrator = context.GetService<IMigrator>();

        // Act
        await migrator
            .MigrateAsync(cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var appliedMigrations = await context
            .Database
            .GetAppliedMigrationsAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal([DatabaseCollationMigrationContract.MigrationId], appliedMigrations);
    }

    private static async Task VerifyExplicitTableDefaultAsync(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = CreateMigrationContext(connection, target);
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var setExplicitDefault = CreateExplicitTableDefaultOperation();

        // Act
        var commands = generator.Generate([setExplicitDefault], context.Model);
        var setCommand = commands[0];

        await ExecuteNonQueryAsync(connection, setCommand.CommandText, cancellationToken)
            .ConfigureAwait(false);

        var tableCollation = await ReadTableCollationAsync(
                connection,
                DatabaseCollationMigrationContract.DependentTable,
                cancellationToken)
            .ConfigureAwait(false);

        var columnCollation = await ReadColumnCollationAsync(
                connection,
                DatabaseCollationMigrationContract.DependentTable,
                "PrincipalId",
                cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Single(commands);
        Assert.DoesNotContain("CONVERT TO CHARACTER SET", setCommand.CommandText, StringComparison.Ordinal);
        Assert.Equal("utf8mb4_bin", tableCollation);
        Assert.Equal(DatabaseCollationMigrationContract.RequiredCollation, columnCollation);
    }

    private static async Task VerifyResetToDatabaseDefaultAsync(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = CreateMigrationContext(connection, target);
        var generator = context.GetService<IMigrationsSqlGenerator>();

        foreach (var command in generator.Generate([CreateExplicitTableDefaultOperation()], context.Model))
        {
            await ExecuteNonQueryAsync(connection, command.CommandText, cancellationToken)
                .ConfigureAwait(false);
        }

        var resetToDatabaseDefault = new AlterTableOperation
        {
            Name = DatabaseCollationMigrationContract.DependentTable,
        };

        resetToDatabaseDefault.SetAnnotation(
            RelationalAnnotationNames.Collation,
            DatabaseCollationMigrationContract.RequiredCollation);

        resetToDatabaseDefault.OldTable.SetAnnotation(RelationalAnnotationNames.Collation, "utf8mb4_bin");

        // Act
        var commands = generator.Generate([resetToDatabaseDefault], context.Model);
        var resetCommand = commands[0];

        await ExecuteNonQueryAsync(connection, resetCommand.CommandText, cancellationToken)
            .ConfigureAwait(false);

        var tableCollation = await ReadTableCollationAsync(
                connection,
                DatabaseCollationMigrationContract.DependentTable,
                cancellationToken)
            .ConfigureAwait(false);

        var columnCollation = await ReadColumnCollationAsync(
                connection,
                DatabaseCollationMigrationContract.DependentTable,
                "PrincipalId",
                cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Single(commands);
        Assert.Equal(DatabaseCollationMigrationContract.RequiredCollation, tableCollation);
        Assert.Equal(DatabaseCollationMigrationContract.RequiredCollation, columnCollation);
    }

    private static AlterTableOperation CreateExplicitTableDefaultOperation()
    {
        var setExplicitDefault = new AlterTableOperation
        {
            Name = DatabaseCollationMigrationContract.DependentTable,
        };

        setExplicitDefault.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");
        setExplicitDefault.SetAnnotation(RelationalAnnotationNames.Collation, "utf8mb4_bin");
        setExplicitDefault.OldTable.SetAnnotation(MySqlAnnotationNames.CharSet, "latin1");
        setExplicitDefault.OldTable.SetAnnotation(
            RelationalAnnotationNames.Collation,
            "latin1_swedish_ci");

        return setExplicitDefault;
    }

    private static async Task VerifyIncompatibleForeignKeyIsRejectedAsync(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var sql = $"""
            CREATE TABLE `{DatabaseCollationMigrationContract.IncompatibleTable}` (
                `Id` int NOT NULL,
                `PrincipalId` char(36) CHARACTER SET utf8mb4 COLLATE utf8mb4_bin NOT NULL,
                PRIMARY KEY (`Id`),
                CONSTRAINT `FK_DokaCollationIncompatible_Principal`
                    FOREIGN KEY (`PrincipalId`)
                    REFERENCES `{DatabaseCollationMigrationContract.PrincipalTable}` (`Id`)
            ) ENGINE = InnoDB;

            """;

        // Act
        var failure = await Record
            .ExceptionAsync(() => ExecuteNonQueryAsync(connection, sql, cancellationToken))
            .ConfigureAwait(false);

        // Assert
        var exception = Assert.IsType<MySqlException>(failure);

        Assert.Equal(GetExpectedForeignKeyDefinitionError(target), exception.Number);
    }

    /// <summary>
    /// Creates existing principal for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    private static async Task CreateExistingPrincipalAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        var sql = $"""
            CREATE TABLE `{DatabaseCollationMigrationContract.PrincipalTable}` (
                `Id` char(36) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci NOT NULL,
                PRIMARY KEY (`Id`)
            ) ENGINE = InnoDB;

            """;

        await ExecuteNonQueryAsync(connection, sql, cancellationToken)
            .ConfigureAwait(false);
    }

    private static DbContextOptions<TContext> CreateOptions<TContext>(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        string historyTable
    )
        where TContext : DbContext => IntegrationTestDbContextOptions
        .Create<TContext>()
        .UseMySql(
            connection,
            IntegrationTestEnvironment.GetServerVersion(target),
            options => options
                .MigrationsAssembly(typeof(MySqlDatabaseCollationMigrationIntegrationTests).Assembly.FullName!)
                .MigrationsHistoryTable(historyTable))
        .Options;

    /// <summary>
    /// Reads database collation for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    private static async Task<string> ReadDatabaseCollationAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    ) => await ExecuteScalarStringAsync(
            connection,
            "SELECT DEFAULT_COLLATION_NAME FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = DATABASE();",
            cancellationToken)
        .ConfigureAwait(false);

    /// <summary>
    /// Reads table collation for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="tableName">The table name.</param>
    private static async Task<string> ReadTableCollationAsync(
        MySqlConnection connection,
        string tableName,
        CancellationToken cancellationToken
    ) => await ExecuteScalarStringAsync(
            connection,
            "SELECT TABLE_COLLATION FROM information_schema.TABLES "
            + $"WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = '{tableName}';",
            cancellationToken)
        .ConfigureAwait(false);

    /// <summary>
    /// Reads column collation for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="tableName">The table name.</param>
    /// <param name="columnName">The column name.</param>
    private static async Task<string> ReadColumnCollationAsync(
        MySqlConnection connection,
        string tableName,
        string columnName,
        CancellationToken cancellationToken
    ) => await ExecuteScalarStringAsync(
            connection,
            "SELECT COLLATION_NAME FROM information_schema.COLUMNS "
            + $"WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = '{tableName}' AND COLUMN_NAME = '{columnName}';",
            cancellationToken)
        .ConfigureAwait(false);

    /// <summary>
    /// Executes scalar string for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="sql">The sql.</param>
    private static async Task<string> ExecuteScalarStringAsync(
        MySqlConnection connection,
        string sql,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var result = await command
            .ExecuteScalarAsync(cancellationToken)
            .ConfigureAwait(false);

        return Assert.IsType<string>(result);
    }

    /// <summary>
    /// Executes non query for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="sql">The sql.</param>
    private static async Task ExecuteNonQueryAsync(
        MySqlConnection connection,
        string sql,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static int GetExpectedForeignKeyDefinitionError(
        IntegrationDatabaseTarget target
    )
    {
        // Pin the engine-specific FK error so an earlier syntax or transport
        // failure cannot satisfy the production regression scenario.

        return target switch
        {
            IntegrationDatabaseTarget.MySql84 or IntegrationDatabaseTarget.MySql97 => 3780,
            IntegrationDatabaseTarget.MariaDb1011
                or IntegrationDatabaseTarget.MariaDb114
                or IntegrationDatabaseTarget.MariaDb118
                or IntegrationDatabaseTarget.MariaDb123 => 1005,
            _ => throw new ArgumentOutOfRangeException(nameof(target)),
        };
    }
}
