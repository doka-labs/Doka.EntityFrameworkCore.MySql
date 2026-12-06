namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlSqlModeContractTests
{
    private static async Task VerifyTextLiteralAsync(
        SqlModeSession session,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        const string payload = "path\\segment 'quoted'\nemoji:\U0001F680";
        var mapping = session
                .Context
                .GetService<IRelationalTypeMappingSource>()
                .FindMapping(typeof(string))
            ?? throw new InvalidOperationException("The provider has no string type mapping.");

        var literal = mapping.GenerateSqlLiteral(payload);
        var expectedHex = Convert.ToHexString(Encoding.UTF8.GetBytes(payload));
        await using var command = session.Connection.CreateCommand();
        command.CommandText = $"SELECT HEX({literal})";

        // Act
        var actualHex = await command
            .ExecuteScalarAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(expectedHex, Assert.IsType<string>(actualHex));
    }

    private static async Task VerifyJsonPathLiteralContractAsync(
        MySqlConnection connection,
        DbContext context,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        const string json = """{"has\\back":"backslash","has\"quote":"quote","apo'stroph":"apostrophe"}""";
        (string PropertyName, string Expected)[] cases =
        [
            ("has\\back", "backslash"),
            ("has\"quote", "quote"),
            ("apo'stroph", "apostrophe"),
        ];

        var queryGenerator = context
            .GetService<IQuerySqlGeneratorFactory>()
            .Create();

        var escapeMethod = queryGenerator
            .GetType()
            .GetMethod(
                "EscapeJsonPathPropertyName",
                BindingFlags.NonPublic | BindingFlags.Static);

        // WHY: The reflected escaping hook is fixture infrastructure, not the
        // server result being qualified by the following literal roundtrip.
        Assert.NotNull(escapeMethod);

        List<(string Expected, object? Actual)> observations = [];

        // Act
        foreach (var (propertyName, expected) in cases)
        {
            var escapedSegment = Assert.IsType<string>(escapeMethod.Invoke(null, [propertyName]));
            var jsonLiteral = MySqlSqlLiteralGenerator.Generate(json);
            var pathLiteral = MySqlSqlLiteralGenerator.Generate($"$.{escapedSegment}");
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT JSON_UNQUOTE(JSON_EXTRACT({jsonLiteral}, {pathLiteral}));";

            var actual = await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false);

            observations.Add((expected, actual));
        }

        // Assert
        Assert.All(
            observations,
            observation =>
                Assert.Equal(observation.Expected, Assert.IsType<string>(observation.Actual)));
    }

    private static async Task VerifyMigrationLiteralContractAsync(
        MySqlConnection connection,
        DbContext context,
        string expectedSqlMode,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        const string tableComment = "table\\comment 'quoted'";
        const string columnComment = "column\\comment 'quoted'";
        const string alteredTableComment = "altered\\table 'quoted'";
        const string addedColumnComment = "added\\column 'quoted'";
        const string alteredColumnComment = "altered\\column 'quoted'";
        const string insertedValue = "inserted\\value 'quoted'";
        const string updatedValue = "updated\\value 'quoted'";
        var tableName = $"SqlModeLiteral_{Guid.NewGuid():N}";
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var createTable = new CreateTableOperation
        {
            Name = tableName,
            Comment = tableComment,
        };

        createTable.Columns.Add(
            new AddColumnOperation
            {
                Table = tableName,
                Name = "Value",
                ClrType = typeof(string),
                ColumnType = "longtext",
                IsNullable = false,
                Comment = columnComment,
            });

        try
        {
            // Act
            // WHY: Comments and data are observed at each step of one migration
            // lifecycle while the same caller-selected SQL mode remains active.
            await ExecuteOperationsAsync(
                    generator,
                    context.Model,
                    context,
                    [
                        createTable,
                        new InsertDataOperation
                        {
                            Table = tableName,
                            Columns = ["Value"],
                            ColumnTypes = ["longtext"],
                            Values = new object[,] { { insertedValue } },
                        },
                    ],
                    cancellationToken)
                .ConfigureAwait(false);

            var createdTableComment = await ReadTableCommentAsync(connection, tableName, cancellationToken)
                .ConfigureAwait(false);

            var createdColumnComment = await ReadColumnCommentAsync(connection, tableName, "Value", cancellationToken)
                .ConfigureAwait(false);

            var insertedHex = await ReadStoredValueHexAsync(connection, tableName, cancellationToken)
                .ConfigureAwait(false);

            var alterTable = new AlterTableOperation
            {
                Name = tableName,
                Comment = alteredTableComment,
                OldTable = { Comment = tableComment },
            };

            var addColumn = new AddColumnOperation
            {
                Table = tableName,
                Name = "AdditionalValue",
                ClrType = typeof(string),
                ColumnType = "longtext",
                IsNullable = true,
                Comment = addedColumnComment,
            };

            await ExecuteOperationsAsync(
                    generator,
                    context.Model,
                    context,
                    [
                        alterTable,
                        addColumn,
                    ],
                    cancellationToken)
                .ConfigureAwait(false);

            var modifiedTableComment = await ReadTableCommentAsync(connection, tableName, cancellationToken)
                .ConfigureAwait(false);

            var additionalColumnComment = await ReadColumnCommentAsync(
                    connection,
                    tableName,
                    addColumn.Name,
                    cancellationToken)
                .ConfigureAwait(false);

            var alterColumn = new AlterColumnOperation
            {
                Table = tableName,
                Name = addColumn.Name,
                ClrType = typeof(string),
                ColumnType = "longtext",
                IsNullable = true,
                Comment = alteredColumnComment,
                OldColumn =
                {
                    ClrType = typeof(string),
                    ColumnType = "longtext",
                    IsNullable = true,
                    Comment = addedColumnComment,
                },
            };

            await ExecuteOperationsAsync(generator, context.Model, context, [alterColumn], cancellationToken)
                .ConfigureAwait(false);

            var modifiedColumnComment = await ReadColumnCommentAsync(
                    connection,
                    tableName,
                    addColumn.Name,
                    cancellationToken)
                .ConfigureAwait(false);

            await ExecuteOperationsAsync(
                    generator,
                    context.Model,
                    context,
                    [
                        new UpdateDataOperation
                        {
                            Table = tableName,
                            Columns = ["Value"],
                            ColumnTypes = ["longtext"],
                            Values = new object[,] { { updatedValue } },
                            KeyColumns = ["Value"],
                            KeyColumnTypes = ["longtext"],
                            KeyValues = new object[,] { { insertedValue } },
                        },
                    ],
                    cancellationToken)
                .ConfigureAwait(false);

            var updatedHex = await ReadStoredValueHexAsync(connection, tableName, cancellationToken)
                .ConfigureAwait(false);

            await ExecuteOperationsAsync(
                    generator,
                    context.Model,
                    context,
                    [
                        new DeleteDataOperation
                        {
                            Table = tableName,
                            KeyColumns = ["Value"],
                            KeyColumnTypes = ["longtext"],
                            KeyValues = new object[,] { { updatedValue } },
                        },
                    ],
                    cancellationToken)
                .ConfigureAwait(false);

            await using var countCommand = connection.CreateCommand();
            countCommand.CommandText = $"SELECT COUNT(*) FROM `{tableName}`;";

            var remainingCount = Convert.ToInt64(
                await countCommand
                    .ExecuteScalarAsync(cancellationToken)
                    .ConfigureAwait(false),
                CultureInfo.InvariantCulture);

            var restoredSqlMode = await ReadSqlModeAsync(connection, cancellationToken)
                .ConfigureAwait(false);

            // Assert
            Assert.Equal(expectedSqlMode, restoredSqlMode);
            Assert.Equal(tableComment, createdTableComment);
            Assert.Equal(columnComment, createdColumnComment);
            Assert.Equal(Convert.ToHexString(Encoding.UTF8.GetBytes(insertedValue)), insertedHex);
            Assert.Equal(alteredTableComment, modifiedTableComment);
            Assert.Equal(addedColumnComment, additionalColumnComment);
            Assert.Equal(alteredColumnComment, modifiedColumnComment);
            Assert.Equal(Convert.ToHexString(Encoding.UTF8.GetBytes(updatedValue)), updatedHex);
            Assert.Equal(0L, remainingCount);
        }
        finally
        {
            await using var dropCommand = connection.CreateCommand();
            dropCommand.CommandText = $"DROP TABLE IF EXISTS `{tableName}`;";
            _ = await dropCommand
                .ExecuteNonQueryAsync(CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task ExecuteOperationsAsync(
        IMigrationsSqlGenerator generator,
        IModel model,
        DbContext context,
        IReadOnlyList<MigrationOperation> operations,
        CancellationToken cancellationToken
    )
    {
        var relationalConnection = context.GetService<IRelationalConnection>();

        foreach (var migrationCommand in generator.Generate(operations, model))
        {
            _ = await migrationCommand
                .ExecuteNonQueryAsync(
                    relationalConnection,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private static async Task<string> ReadTableCommentAsync(
        MySqlConnection connection,
        string tableName,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TABLE_COMMENT FROM information_schema.TABLES "
            + "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName;";

        command.Parameters.AddWithValue("@tableName", tableName);

        return Assert.IsType<string>(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false));
    }

    private static async Task<string> ReadColumnCommentAsync(
        MySqlConnection connection,
        string tableName,
        string columnName,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COLUMN_COMMENT FROM information_schema.COLUMNS "
            + "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName AND COLUMN_NAME = @columnName;";

        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@columnName", columnName);

        return Assert.IsType<string>(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false));
    }

    private static async Task<string> ReadStoredValueHexAsync(
        MySqlConnection connection,
        string tableName,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT HEX(`Value`) FROM `{tableName}`;";

        return Assert.IsType<string>(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false));
    }
}
