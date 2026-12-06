namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class TemporalTableIntegrationTests
{
    private static async Task VerifyTemporalShapeAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Act
        var shape = await ReadTableShapeAsync(schema, cancellationToken);

        // Assert
        Assert.Equal(1, shape.TableCount);
        Assert.Equal(2, shape.TypedPeriodColumnCount);

        if (IsMySql(schema.Target))
        {
            Assert.Equal("BASE TABLE", shape.TableType);
            Assert.Equal("InnoDB", shape.TableEngine);
            Assert.Equal(1, shape.HistoryTableCount);
            Assert.Equal("BASE TABLE", shape.HistoryTableType);
            Assert.Equal("InnoDB", shape.HistoryTableEngine);
            Assert.Equal(shape.ColumnCount, shape.HistoryColumnCount);
            Assert.Equal(3, shape.BeforeDmlTriggerCount);

            return;
        }

        Assert.Equal("SYSTEM VERSIONED", shape.TableType);
        Assert.Equal(0, shape.HistoryTableCount);
        Assert.Equal(2, shape.GeneratedPeriodColumnCount);
    }

    private static async Task VerifyNonTemporalShapeAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Act
        var shape = await ReadTableShapeAsync(schema, cancellationToken);

        // Assert
        AssertNonTemporalShape(shape);
    }

    private static async Task VerifyDisablingVersioningAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Act
        await MigrateAsync(schema, schema.TemporalContext, schema.NonTemporalContext, cancellationToken);
        var shape = await ReadTableShapeAsync(schema, cancellationToken);

        // Assert
        AssertNonTemporalShape(shape);
    }

    private static async Task VerifyTemporalDropAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Act
        await MigrateAsync(schema, schema.TemporalContext, schema.EmptyContext, cancellationToken);
        var shape = await ReadTableShapeAsync(schema, cancellationToken);

        // Assert
        AssertRemovedShape(shape);
    }

    private static async Task VerifyNonTemporalDropAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Act
        await MigrateAsync(schema, schema.NonTemporalContext, schema.EmptyContext, cancellationToken);
        var shape = await ReadTableShapeAsync(schema, cancellationToken);

        // Assert
        AssertRemovedShape(shape);
    }

    private static void AssertNonTemporalShape(
        TableShape shape
    )
    {
        Assert.Equal(1, shape.TableCount);
        Assert.Equal("BASE TABLE", shape.TableType);
        Assert.Equal(0, shape.HistoryTableCount);
        Assert.Equal(0, shape.PeriodColumnCount);
        Assert.Equal(0, shape.TriggerCount);
    }

    private static void AssertRemovedShape(
        TableShape shape
    )
    {
        Assert.Equal(0, shape.TableCount);
        Assert.Equal(0, shape.HistoryTableCount);
        Assert.Equal(0, shape.TriggerCount);
    }

    private static async Task<TableShape> ReadTableShapeAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        var connection = schema.Connection;

        var typedPeriodColumnCount = await CountAsync(
            connection,
            """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName
              AND COLUMN_NAME IN (@periodStart, @periodEnd)
              AND DATA_TYPE = @dataType
              AND DATETIME_PRECISION = 6
              AND IS_NULLABLE = 'NO';
            """,
            cancellationToken,
            ("@tableName", TableName),
            ("@periodStart", PeriodStartColumnName),
            ("@periodEnd", PeriodEndColumnName),
            ("@dataType", IsMySql(schema.Target)
                ? "datetime"
                : "timestamp"));

        var periodColumnCount = await CountAsync(
            connection,
            """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName
              AND COLUMN_NAME IN (@periodStart, @periodEnd);
            """,
            cancellationToken,
            ("@tableName", TableName),
            ("@periodStart", PeriodStartColumnName),
            ("@periodEnd", PeriodEndColumnName));

        var generatedPeriodColumnCount = await CountAsync(
            connection,
            """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName
              AND (
                  (COLUMN_NAME = @periodStart AND UPPER(TRIM(GENERATION_EXPRESSION)) = 'ROW START')
                  OR (COLUMN_NAME = @periodEnd AND UPPER(TRIM(GENERATION_EXPRESSION)) = 'ROW END')
              );
            """,
            cancellationToken,
            ("@tableName", TableName),
            ("@periodStart", PeriodStartColumnName),
            ("@periodEnd", PeriodEndColumnName));

        var triggerCount = await CountAsync(
            connection,
            """
            SELECT COUNT(*)
            FROM information_schema.TRIGGERS
            WHERE TRIGGER_SCHEMA = DATABASE()
              AND EVENT_OBJECT_TABLE = @tableName;
            """,
            cancellationToken,
            ("@tableName", TableName));

        var beforeDmlTriggerCount = await CountAsync(
            connection,
            """
            SELECT COUNT(*)
            FROM information_schema.TRIGGERS
            WHERE TRIGGER_SCHEMA = DATABASE()
              AND EVENT_OBJECT_TABLE = @tableName
              AND ACTION_TIMING = 'BEFORE'
              AND EVENT_MANIPULATION IN ('INSERT', 'UPDATE', 'DELETE');
            """,
            cancellationToken,
            ("@tableName", TableName));

        return new TableShape(
            await CountTablesAsync(connection, TableName, cancellationToken),
            await ReadTableTypeAsync(connection, TableName, cancellationToken),
            await ReadTableEngineAsync(connection, TableName, cancellationToken),
            await CountColumnsAsync(connection, TableName, cancellationToken),
            periodColumnCount,
            typedPeriodColumnCount,
            generatedPeriodColumnCount,
            await CountTablesAsync(connection, HistoryTableName, cancellationToken),
            await ReadTableTypeAsync(connection, HistoryTableName, cancellationToken),
            await ReadTableEngineAsync(connection, HistoryTableName, cancellationToken),
            await CountColumnsAsync(connection, HistoryTableName, cancellationToken),
            triggerCount,
            beforeDmlTriggerCount);
    }

    /// <summary>Counts the tables in the current database.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="tableName">The mapped table whose schema metadata is read.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static Task<int> CountTablesAsync(
        MySqlConnection connection,
        string tableName,
        CancellationToken cancellationToken
    )
    {
        return CountAsync(
            connection,
            """
            SELECT COUNT(*)
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName;
            """,
            cancellationToken,
            ("@tableName", tableName));
    }

    /// <summary>Counts the columns in the current database.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="tableName">The mapped table whose schema metadata is read.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static Task<int> CountColumnsAsync(
        MySqlConnection connection,
        string tableName,
        CancellationToken cancellationToken
    )
    {
        return CountAsync(
            connection,
            """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName;
            """,
            cancellationToken,
            ("@tableName", tableName));
    }

    /// <summary>Reads the table type from the current database.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="tableName">The mapped table whose schema metadata is read.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<string?> ReadTableTypeAsync(
        MySqlConnection connection,
        string tableName,
        CancellationToken cancellationToken
    )
    {
        // WHY: A table that does not exist has no type; the shape reports that as null.
        return await ExecuteScalarAsync(
            connection,
            """
            SELECT TABLE_TYPE
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName;
            """,
            cancellationToken,
            ("@tableName", tableName)) as string;
    }

    /// <summary>Reads the table engine from the current database.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="tableName">The mapped table whose schema metadata is read.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<string?> ReadTableEngineAsync(
        MySqlConnection connection,
        string tableName,
        CancellationToken cancellationToken
    )
    {
        // WHY: A table that does not exist has no engine; the shape reports that as null.
        return await ExecuteScalarAsync(
            connection,
            """
            SELECT ENGINE
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName;
            """,
            cancellationToken,
            ("@tableName", tableName)) as string;
    }

    private sealed record TableShape(
        int TableCount,
        string? TableType,
        string? TableEngine,
        int ColumnCount,
        int PeriodColumnCount,
        int TypedPeriodColumnCount,
        int GeneratedPeriodColumnCount,
        int HistoryTableCount,
        string? HistoryTableType,
        string? HistoryTableEngine,
        int HistoryColumnCount,
        int TriggerCount,
        int BeforeDmlTriggerCount
    );
}
