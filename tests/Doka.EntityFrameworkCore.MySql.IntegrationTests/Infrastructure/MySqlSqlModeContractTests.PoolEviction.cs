namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

public sealed partial class MySqlSqlModeContractTests
{
    private static async Task VerifyPoolReuseAfterFailureAsync(
        string baseConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        const string expectedSqlMode = "ANSI_QUOTES,STRICT_TRANS_TABLES";

        var pooledConnectionString = new MySqlConnectionStringBuilder(baseConnectionString)
        {
            Pooling = true,
            MaximumPoolSize = 1,
            MinimumPoolSize = 0,
            ConnectionReset = false,
            ConnectionIdleTimeout = 37,
        }.ConnectionString;

        var firstConnectionId = 0;
        string firstRestoredMode;
        Exception? migrationFailure;

        // Act
        await using (var first = new MySqlConnection(pooledConnectionString))
        {
            await MySqlConnection
                .ClearPoolAsync(first, cancellationToken)
                .ConfigureAwait(false);

            await first
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            firstConnectionId = first.ServerThread;
            await SetSqlModeAsync(first, expectedSqlMode, cancellationToken)
                .ConfigureAwait(false);

            await using var context = new SqlModeContractContext(
                IntegrationTestDbContextOptions
                    .Create<SqlModeContractContext>()
                    .UseMySql(first, serverVersion)
                    .Options);

            var generator = context.GetService<IMigrationsSqlGenerator>();
            var relationalConnection = context.GetService<IRelationalConnection>();
            var operation = new AddColumnOperation
            {
                Table = $"MissingPooledSqlModeTarget_{Guid.NewGuid():N}",
                Name = "Value",
                ClrType = typeof(string),
                ColumnType = "varchar(64)",
                IsNullable = true,
                Comment = "path\\segment",
            };

            var command = Assert.Single(generator.Generate([operation], context.Model));

            migrationFailure = await Record.ExceptionAsync(async () =>
                await command
                    .ExecuteNonQueryAsync(
                        relationalConnection,
                        cancellationToken: cancellationToken)
                    .ConfigureAwait(false));

            firstRestoredMode = await ReadSqlModeAsync(first, cancellationToken)
                .ConfigureAwait(false);
        }

        await using var second = new MySqlConnection(pooledConnectionString);
        await second
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.IsType<MySqlException>(migrationFailure);
        Assert.Equal(expectedSqlMode, firstRestoredMode);
        Assert.Equal(firstConnectionId, second.ServerThread);
        Assert.Equal(
            expectedSqlMode,
            await ReadSqlModeAsync(second, cancellationToken)
                .ConfigureAwait(false));

        await MySqlConnection
            .ClearPoolAsync(second, cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task VerifyCleanupFailureEvictsCallerConnectionAsync(
        string baseConnectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var tableName = $"SqlModeCleanupFailure_{Guid.NewGuid():N}";
        var connectionString = new MySqlConnectionStringBuilder(baseConnectionString)
        {
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
            Pooling = true,
            MaximumPoolSize = 1,
            MinimumPoolSize = 0,
            ConnectionReset = false,
        }.ConnectionString;

        await using var connection = new MySqlConnection(connectionString);
        await MySqlConnection
            .ClearPoolAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        var originalConnectionId = connection.ServerThread;

        await using var context = new SqlModeContractContext(
            IntegrationTestDbContextOptions
                .Create<SqlModeContractContext>()
                .AddInterceptors(new RestoreFailureInterceptor())
                .UseMySql(connection, serverVersion)
                .Options);

        try
        {
            await using (var createTable = connection.CreateCommand())
            {
                createTable.CommandText = $"CREATE TABLE `{tableName}` (`Id` int NOT NULL);";
                _ = await createTable
                    .ExecuteNonQueryAsync(cancellationToken)
                    .ConfigureAwait(false);
            }

            var operation = new AddColumnOperation
            {
                Table = tableName,
                Name = "Value",
                ClrType = typeof(string),
                ColumnType = "varchar(64)",
                IsNullable = true,
                Comment = "path\\segment",
            };

            var generator = context.GetService<IMigrationsSqlGenerator>();
            var relationalConnection = context.GetService<IRelationalConnection>();
            var migrationCommand = Assert.Single(generator.Generate([operation], context.Model));

            // Act
            var caught = await Record.ExceptionAsync(async () =>
                await migrationCommand
                    .ExecuteNonQueryAsync(
                        relationalConnection,
                        cancellationToken: cancellationToken)
                    .ConfigureAwait(false));

            var stateAfterFailure = connection.State;

            await connection
                .OpenAsync(cancellationToken)
                .ConfigureAwait(false);

            // Assert
            var exception = Assert.IsType<MySqlMigrationSessionCleanupException>(caught);

            Assert.Equal(RestoreFailureInterceptor.FailureMessage, exception.InnerException?.Message);
            Assert.Equal(ConnectionState.Closed, stateAfterFailure);
            Assert.NotEqual(originalConnectionId, connection.ServerThread);
        }
        finally
        {
            if (connection.State != ConnectionState.Open)
            {
                await connection
                    .OpenAsync(CancellationToken.None)
                    .ConfigureAwait(false);
            }

            await using var dropTable = connection.CreateCommand();
            dropTable.CommandText = $"DROP TABLE IF EXISTS `{tableName}`;";
            _ = await dropTable
                .ExecuteNonQueryAsync(CancellationToken.None)
                .ConfigureAwait(false);

            await MySqlConnection
                .ClearPoolAsync(connection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static void VerifySynchronousCleanupFailurePoolEviction(
        string baseConnectionString,
        MySqlServerVersion serverVersion
    )
    {
        // Arrange
        var tableName = $"SyncSqlModeCleanupFailure_{Guid.NewGuid():N}";
        var connectionString = new MySqlConnectionStringBuilder(baseConnectionString)
        {
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
            Pooling = true,
            MaximumPoolSize = 1,
            MinimumPoolSize = 0,
            ConnectionReset = false,
        }.ConnectionString;

        using var connection = new MySqlConnection(connectionString);
        MySqlConnection.ClearPool(connection);
        connection.Open();
        var originalConnectionId = connection.ServerThread;

        using var context = new SqlModeContractContext(
            IntegrationTestDbContextOptions
                .Create<SqlModeContractContext>()
                .AddInterceptors(new RestoreFailureInterceptor())
                .UseMySql(connection, serverVersion)
                .Options);

        try
        {
            using (var createTable = connection.CreateCommand())
            {
                createTable.CommandText = $"CREATE TABLE `{tableName}` (`Id` int NOT NULL);";
                _ = createTable.ExecuteNonQuery();
            }

            var operation = new AddColumnOperation
            {
                Table = tableName,
                Name = "Value",
                ClrType = typeof(string),
                ColumnType = "varchar(64)",
                IsNullable = true,
                Comment = "path\\segment",
            };

            var generator = context.GetService<IMigrationsSqlGenerator>();
            var relationalConnection = context.GetService<IRelationalConnection>();
            var migrationCommand = Assert.Single(generator.Generate([operation], context.Model));

            // Act
            var caught = Record.Exception(() =>
                migrationCommand.ExecuteNonQuery(relationalConnection));

            var stateAfterFailure = connection.State;

            connection.Open();

            // Assert
            var exception = Assert.IsType<MySqlMigrationSessionCleanupException>(caught);

            Assert.Equal(RestoreFailureInterceptor.FailureMessage, exception.InnerException?.Message);
            Assert.Equal(ConnectionState.Closed, stateAfterFailure);
            Assert.NotEqual(originalConnectionId, connection.ServerThread);
        }
        finally
        {
            if (connection.State != ConnectionState.Open)
            {
                connection.Open();
            }

            using var dropTable = connection.CreateCommand();
            dropTable.CommandText = $"DROP TABLE IF EXISTS `{tableName}`;";
            _ = dropTable.ExecuteNonQuery();

            MySqlConnection.ClearPool(connection);
        }
    }

    private sealed class RestoreFailureInterceptor : DbCommandInterceptor
    {
        internal const string FailureMessage = "Injected sql_mode restore failure.";

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result
        )
        {
            ThrowWhenRestoreCommand(command);

            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default
        )
        {
            ThrowWhenRestoreCommand(command);

            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }

        private static void ThrowWhenRestoreCommand(
            DbCommand command
        )
        {
            if (command.CommandText.Contains("@__doka_previous_sql_mode", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(FailureMessage);
            }
        }
    }
}
