namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Loads tables and views from INFORMATION_SCHEMA.TABLES into the
/// <see cref="ScaffoldingPipelineContext.DatabaseModel" /> and populates
/// <see cref="ScaffoldingPipelineContext.TableLookup" /> for the downstream loaders.
/// Attaches the table-level CharSet, Collation, and StorageEngine annotations. MariaDB
/// reports native temporal tables as SYSTEM VERSIONED; that table type is preserved as
/// source metadata and completed by <see cref="TemporalTableLoader" />.
/// </summary>
internal static class TableLoader
{
    public static void Load(
        ScaffoldingPipelineContext context
    )
    {
        ArgumentNullException.ThrowIfNull(context);

        using var command = context.Connection.CreateCommand();
        var sql = new StringBuilder(
            """
            SELECT
                TABLE_NAME,
                TABLE_COLLATION,
                TABLE_COMMENT,
                ENGINE,
                TABLE_TYPE
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_TYPE IN ('BASE TABLE', 'VIEW', 'SYSTEM VERSIONED')
            """);

        ScaffoldingHelpers.AppendTableNameFilter(sql, command, context.TableFilter);
        sql.Append(" ORDER BY TABLE_NAME;");
        command.CommandText = sql.ToString();

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var tableName = reader.GetString(0);

            if (!context.TableFilter.Matches(tableName))
            {
                continue;
            }

            if (context.TemporalHistoryTables.Contains((context.DatabaseName, tableName)))
            {
                continue;
            }

            var table = ReadTable(context, reader, tableName);

            context.DatabaseModel.Tables.Add(table);
            context.TableLookup[tableName] = table;
            context.DatabaseTables[(context.DatabaseName, tableName)] = table;
        }
    }

    /// <summary>Creates the table or view of the current row with its comment, engine, collation and character set.</summary>
    private static DatabaseTable ReadTable(
        ScaffoldingPipelineContext context,
        DbDataReader reader,
        string tableName
    )
    {
        var tableType = reader.IsDBNull(4)
            ? "BASE TABLE"
            : reader.GetString(4);

        var isView = string.Equals(tableType, "VIEW", StringComparison.OrdinalIgnoreCase);
        var isSystemVersioned = string.Equals(
            tableType,
            "SYSTEM VERSIONED",
            StringComparison.OrdinalIgnoreCase);

        var comment = reader.IsDBNull(2)
            ? null
            : reader.GetString(2);

        if (string.IsNullOrEmpty(comment))
        {
            comment = null;
        }

        var table = isView
            ? new DatabaseView
            {
                Database = context.DatabaseModel,
                Name = tableName,
                Schema = context.QualifyNamesWithSchema
                    ? context.DatabaseName
                    : null,
                Comment = comment,
            }
            : new DatabaseTable
            {
                Database = context.DatabaseModel,
                Name = tableName,
                Schema = context.QualifyNamesWithSchema
                    ? context.DatabaseName
                    : null,
                Comment = comment,
            };

        var tableCollation = reader.IsDBNull(1)
            ? null
            : reader.GetString(1);

        var storageEngine = reader.IsDBNull(3)
            ? null
            : reader.GetString(3);

        if (!string.IsNullOrWhiteSpace(storageEngine))
        {
            table.SetAnnotation(MySqlAnnotationNames.StorageEngine, storageEngine);
        }

        if (isSystemVersioned)
        {
            table.SetAnnotation(MySqlAnnotationNames.TemporalSourceIsTemporal, true);
        }

        if (!string.IsNullOrWhiteSpace(tableCollation))
        {
            table.SetAnnotation(RelationalAnnotationNames.Collation, tableCollation);

            var charSet = ScaffoldingHelpers.DeriveCharSetFromCollation(tableCollation);

            if (!string.IsNullOrWhiteSpace(charSet))
            {
                table.SetAnnotation(MySqlAnnotationNames.CharSet, charSet);
            }
        }

        return table;
    }
}
