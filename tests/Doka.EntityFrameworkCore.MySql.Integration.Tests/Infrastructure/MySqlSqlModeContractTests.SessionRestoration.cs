namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlSqlModeContractTests
{
    private static async Task VerifyFailedMigrationRestoresSessionAsync(
        MySqlConnection connection,
        DbContext context,
        string expectedSqlMode,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        const string callerVariableValue = "caller-owned";
        var missingTable = $"MissingSqlModeTarget_{Guid.NewGuid():N}";
        var connectionId = connection.ServerThread;
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var relationalConnection = context.GetService<IRelationalConnection>();
        var operation = new AddColumnOperation
        {
            Table = missingTable,
            Name = "Value",
            ClrType = typeof(string),
            ColumnType = "varchar(64)",
            IsNullable = true,
            Comment = "path\\segment",
        };

        await using (var setVariable = connection.CreateCommand())
        {
            setVariable.CommandText = "/*! SET @__doka_previous_sql_mode = 'caller-owned' */;";
            _ = await setVariable
                .ExecuteNonQueryAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        var migrationCommand = Assert.Single(generator.Generate([operation], context.Model));

        // Act
        var exception = await Assert.ThrowsAsync<MySqlException>(async () =>
            await migrationCommand
                .ExecuteNonQueryAsync(
                    relationalConnection,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false));

        // Assert
        Assert.NotEqual(0, exception.Number);
        Assert.Equal(connectionId, connection.ServerThread);
        Assert.Equal(
            expectedSqlMode,
            await ReadSqlModeAsync(connection, cancellationToken)
                .ConfigureAwait(false));

        await using var verify = connection.CreateCommand();
        verify.CommandText = "SELECT /*! @__doka_previous_sql_mode */, 1;";

        await using var reader = await verify
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        Assert.True(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal(callerVariableValue, reader.GetString(0));
        Assert.Equal(1, reader.GetInt32(1));
    }

    private static void VerifySynchronousFailedMigrationSessionRestoration(
        MySqlConnection connection,
        DbContext context
    )
    {
        // Arrange
        const string expectedSqlMode = "ANSI_QUOTES,STRICT_TRANS_TABLES";
        using (var setMode = connection.CreateCommand())
        {
            setMode.CommandText = "SET SESSION sql_mode = @sqlMode;";
            setMode.Parameters.AddWithValue("@sqlMode", expectedSqlMode);
            _ = setMode.ExecuteNonQuery();
        }

        var generator = context.GetService<IMigrationsSqlGenerator>();
        var relationalConnection = context.GetService<IRelationalConnection>();
        var operation = new AddColumnOperation
        {
            Table = $"MissingSyncSqlModeTarget_{Guid.NewGuid():N}",
            Name = "Value",
            ClrType = typeof(string),
            ColumnType = "varchar(64)",
            IsNullable = true,
            Comment = "path\\segment",
        };

        var migrationCommand = Assert.Single(generator.Generate([operation], context.Model));

        // Act
        var caught = Record.Exception(() =>
            migrationCommand.ExecuteNonQuery(relationalConnection));

        using var verify = connection.CreateCommand();
        verify.CommandText = "SELECT @@SESSION.sql_mode, 1;";

        using var reader = verify.ExecuteReader();

        // Assert
        Assert.IsType<MySqlException>(caught);
        Assert.True(reader.Read());
        Assert.Equal(expectedSqlMode, reader.GetString(0));
        Assert.Equal(1, reader.GetInt32(1));
    }
}
