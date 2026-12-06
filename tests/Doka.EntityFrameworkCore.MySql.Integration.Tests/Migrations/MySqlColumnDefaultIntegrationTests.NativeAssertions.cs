namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlColumnDefaultIntegrationTests
{
    /// <summary>
    /// Verifies initial defaults for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="table">The migrated table the defaults are read from.</param>
    private static async Task VerifyInitialDefaultsAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connection = table.Connection;
        var tableName = table.Name;
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT DATE_FORMAT(`DateValue`, '%Y-%m-%d'), "
            + "TIME_FORMAT(`TimeValue`, '%H:%i:%s.%f'), HEX(`CharValue`), "
            + "TIME_FORMAT(`DurationValue`, '%H:%i:%s.%f'), "
            + "CAST(`MaximumDurationValue` AS CHAR), CAST(`MinimumDurationValue` AS CHAR), "
            + "JSON_LENGTH(`JsonValue`), HEX(`GuidValue`), "
            + "ST_X(`SpatialValue`), ST_Y(`SpatialValue`), ST_SRID(`SpatialValue`) "
            + $"FROM `{tableName}` WHERE `Id` = 1;";

        // Act
        await using var reader = await command
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal("2026-08-17", reader.GetString(0));
        Assert.Equal("12:34:56.123456", reader.GetString(1));
        Assert.Equal("5C", reader.GetString(2));
        Assert.Equal("27:00:00.123456", reader.GetString(3));
        Assert.Equal("838:59:59.000000", reader.GetString(4));
        Assert.Equal("-838:59:59.000000", reader.GetString(5));
        Assert.Equal(0L, reader.GetInt64(6));
        Assert.Equal(GuidDefaultHex, reader.GetString(7));
        Assert.Equal(1D, reader.GetDouble(8));
        Assert.Equal(2D, reader.GetDouble(9));
        Assert.Equal(4326L, reader.GetInt64(10));
    }

    /// <summary>
    /// Verifies json metadata for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="table">The migrated table the defaults are read from.</param>
    private static async Task VerifyJsonMetadataAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connection = table.Connection;
        var tableName = table.Name;
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COLUMN_COMMENT, EXTRA FROM information_schema.COLUMNS "
            + "WHERE TABLE_SCHEMA = DATABASE() "
            + "AND TABLE_NAME = @tableName "
            + "AND COLUMN_NAME = 'JsonValue';";

        command.Parameters.AddWithValue("@tableName", tableName);

        // Act
        await using var reader = await command
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        Assert.Equal("json\\comment", reader.GetString(0));
        Assert.Contains("INVISIBLE", reader.GetString(1), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies guid default metadata for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="table">The migrated table whose GUID default is read.</param>
    private static async Task VerifyGuidCatalogDefaultAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var serverVersion = table.ServerVersion;
        await using var catalogCommand = table.Connection.CreateCommand();
        catalogCommand.CommandText = "SELECT HEX(COLUMN_DEFAULT), OCTET_LENGTH(COLUMN_DEFAULT) "
            + "FROM information_schema.COLUMNS "
            + "WHERE TABLE_SCHEMA = DATABASE() "
            + "AND TABLE_NAME = @tableName "
            + "AND COLUMN_NAME = 'GuidValue';";

        catalogCommand.Parameters.AddWithValue("@tableName", table.Name);

        // Act
        await using var reader = await catalogCommand
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(
            await reader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        var catalogDefaultHex = reader.GetString(0);
        var catalogLength = reader.GetInt64(1);

        if (!serverVersion.IsMariaDb)
        {
            Assert.Equal(
                "30783031393842464532353537333730",
                catalogDefaultHex,
                ignoreCase: true);

            Assert.Equal(16L, catalogLength);
        }
        else if (serverVersion.Version >= new Version(11, 8))
        {
            var expectedCatalogText = $"x'{GuidDefaultHex.ToLowerInvariant()}'";
            var expectedCatalogHex = Convert.ToHexString(
                expectedCatalogText
                    .Select(static character => (byte)character)
                    .ToArray());

            Assert.Equal(expectedCatalogHex, catalogDefaultHex, ignoreCase: true);
            Assert.Equal(expectedCatalogText.Length, catalogLength);
        }
        else
        {
            var completeTextHex = Convert.ToHexString(
                GuidDefaultHex
                    .ToLowerInvariant()
                    .Select(static character => (byte)character)
                    .ToArray());

            Assert.DoesNotContain(GuidDefaultHex, catalogDefaultHex, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(completeTextHex, catalogDefaultHex, StringComparison.OrdinalIgnoreCase);
            Assert.True(catalogLength < 35L);
        }
    }

    private static async Task VerifyGuidShowCreateDefaultAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var serverVersion = table.ServerVersion;
        await using var showCreateCommand = table.Connection.CreateCommand();
        showCreateCommand.CommandText = $"SHOW CREATE TABLE `{table.Name}`;";

        // Act
        await using var showCreateReader = await showCreateCommand
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.True(
            await showCreateReader
                .ReadAsync(cancellationToken)
                .ConfigureAwait(false));

        var createTableSql = showCreateReader.GetString(1);

        if (serverVersion.IsMariaDb
            && serverVersion.Version < new Version(11, 8))
        {
            Assert.DoesNotContain(GuidDefaultHex, createTableSql, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            Assert.Contains(GuidDefaultHex, createTableSql, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static async Task<AddedDefaults> ReadAddedDefaultsAsync(
        DefaultTable table,
        int id,
        CancellationToken cancellationToken
    )
    {
        await using var command = table.Connection.CreateCommand();
        command.CommandText = "SELECT DATE_FORMAT(`AddedDate`, '%Y-%m-%d'), "
            + $"TIME_FORMAT(`AddedTime`, '%H:%i:%s.%f') FROM `{table.Name}` WHERE `Id` = @id;";

        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!await reader
            .ReadAsync(cancellationToken)
            .ConfigureAwait(false))
        {
            throw new InvalidOperationException($"Row {id} does not exist in the column default table.");
        }

        return new AddedDefaults(reader.GetString(0), reader.GetString(1));
    }
}
