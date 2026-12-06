namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlColumnDefaultIntegrationTests
{
    private static async Task VerifyNullableTemporalRepairAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var tableName = table.Name;
        var timestampRepair = CreateRequiredColumnRepair<DateTime>(
            tableName,
            "RepairTimestamp",
            "timestamp(6)");

        timestampRepair.DefaultValueSql = "CURRENT_TIMESTAMP(6)";

        MigrationOperation[] operations =
        [
            CreateRequiredColumnRepair<DateOnly>(
                tableName,
                "RepairDate",
                "date",
                new DateOnly(2026, 8, 21)),
            CreateRequiredColumnRepair<DateTime>(
                tableName,
                "RepairDateTime",
                "datetime(6)",
                new DateTime(2026, 8, 21, 12, 34, 56)),
            timestampRepair,
        ];

        // Act
        await ExecuteAsync(table, operations, cancellationToken)
            .ConfigureAwait(false);

        await using var command = table.Connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM `{tableName}` "
            + "WHERE `RepairDate` = DATE '2026-08-21' "
            + "AND `RepairDateTime` = TIMESTAMP '2026-08-21 12:34:56' "
            + "AND `RepairTimestamp` IS NOT NULL;";

        var repairedRows = Convert.ToInt64(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false),
            CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(2L, repairedRows);
    }

    private static async Task VerifyInvalidTemporalRepairAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var invalidRepair = CreateRequiredColumnRepair<DateTime>(
            table.Name,
            "InvalidRepairTimestamp",
            "timestamp(6)");

        invalidRepair.DefaultValueSql = "TIMESTAMP '0001-01-01 00:00:00'";

        // Act
        var failure = await Record
            .ExceptionAsync(() => ExecuteAsync(table, [invalidRepair], cancellationToken))
            .ConfigureAwait(false);

        await using var command = table.Connection.CreateCommand();
        command.CommandText = "SELECT IS_NULLABLE FROM information_schema.COLUMNS "
            + "WHERE TABLE_SCHEMA = DATABASE() "
            + $"AND TABLE_NAME = '{table.Name}' "
            + "AND COLUMN_NAME = 'InvalidRepairTimestamp';";

        var invalidColumnNullability = Convert.ToString(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false),
            CultureInfo.InvariantCulture);

        // Assert
        var exception = Assert.IsType<MySqlException>(failure);

        Assert.Equal(1292, exception.Number);
        Assert.Equal("YES", invalidColumnNullability);
    }

    private static Task VerifyImplicitConstrainedRepairAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // WHY: SQL generation is synchronous; the token only guards entry.
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var tableName = table.Name;
        AlterColumnOperation[] implicitRepairs =
        [
            CreateRequiredColumnRepair<string>(tableName, "RepairJson", "json"),
            CreateRequiredColumnRepair<byte[]>(tableName, "RepairSpatial", "point"),
            CreateRequiredColumnRepair<string>(tableName, "RepairEnum", "enum('alpha','beta')"),
            CreateRequiredColumnRepair<int>(tableName, "RepairChecked", "int"),
        ];

        // Act
        var failures = implicitRepairs
            .Select(repair => (
                repair.Name,
                Exception: Record.Exception(() => table.Generator.Generate([repair], table.Model))))
            .ToList();

        // Assert
        Assert.All(
            failures,
            failure =>
            {
                var exception = Assert.IsType<InvalidOperationException>(failure.Exception);

                Assert.Contains("application contract", exception.Message, StringComparison.Ordinal);
                Assert.DoesNotContain(failure.Name, exception.Message, StringComparison.Ordinal);
            });

        return Task.CompletedTask;
    }

    private static async Task VerifyExplicitConstrainedRepairAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var tableName = table.Name;
        var jsonRepair = CreateRequiredColumnRepair<string>(
            tableName,
            "RepairJson",
            "json",
            "{}");

        var spatialRepair = CreateRequiredColumnRepair<byte[]>(
            tableName,
            "RepairSpatial",
            "point");

        spatialRepair.DefaultValueSql = "ST_GeomFromText('POINT(0 0)')";
        var enumRepair = CreateRequiredColumnRepair<string>(
            tableName,
            "RepairEnum",
            "enum('alpha','beta')",
            "alpha");

        var checkedRepair = CreateRequiredColumnRepair<int>(
            tableName,
            "RepairChecked",
            "int",
            1);

        // Act
        await ExecuteAsync(
                table,
                [jsonRepair, spatialRepair, enumRepair, checkedRepair],
                cancellationToken)
            .ConfigureAwait(false);

        await using var command = table.Connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM `{tableName}` "
            + "WHERE JSON_LENGTH(`RepairJson`) = 0 "
            + "AND ST_X(`RepairSpatial`) = 0 "
            + "AND ST_Y(`RepairSpatial`) = 0 "
            + "AND `RepairEnum` = 'alpha' "
            + "AND `RepairChecked` = 1;";

        var repairedRows = Convert.ToInt64(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false),
            CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(2L, repairedRows);
    }

    private static AlterColumnOperation CreateRequiredColumnRepair<TValue>(
        string tableName,
        string columnName,
        string columnType,
        object? defaultValue = null
    )
    {
        return new AlterColumnOperation
        {
            Table = tableName,
            Name = columnName,
            ClrType = typeof(TValue),
            ColumnType = columnType,
            IsNullable = false,
            DefaultValue = defaultValue,
            OldColumn =
            {
                ClrType = typeof(TValue),
                ColumnType = columnType,
                IsNullable = true,
            },
        };
    }
}
