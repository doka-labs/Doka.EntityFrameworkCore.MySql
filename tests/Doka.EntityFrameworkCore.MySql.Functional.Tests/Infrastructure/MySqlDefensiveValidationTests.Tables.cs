namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlDefensiveValidationTests
{
    // -- CharSet identifier validation --

    [Fact]
    public void AppendTableOptions_rejects_charset_with_whitespace_injection()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new CreateTableOperation
        {
            Name = "InjectionTest",
            Columns =
            {
                new AddColumnOperation
                {
                    Name = "Id",
                    ClrType = typeof(int),
                    ColumnType = "int",
                },
            },
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4; DROP TABLE users");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(MySqlAnnotationNames.CharSet, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AppendTableOptions_rejects_storage_engine_with_backtick()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new CreateTableOperation
        {
            Name = "InjectionTest",
            Columns =
            {
                new AddColumnOperation
                {
                    Name = "Id",
                    ClrType = typeof(int),
                    ColumnType = "int",
                },
            },
        };

        operation.SetAnnotation(MySqlAnnotationNames.StorageEngine, "InnoDB`");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(MySqlAnnotationNames.StorageEngine, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AppendTableOptions_accepts_valid_charset()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new CreateTableOperation
        {
            Name = "ValidTest",
            Columns =
            {
                new AddColumnOperation
                {
                    Name = "Id",
                    ClrType = typeof(int),
                    ColumnType = "int",
                },
            },
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        // Should not throw.

        // Act
        var commands = generator.Generate([operation], context.Model);
        var sql = string.Join("\n", commands.Select(c => c.CommandText));

        // Assert
        Assert.Contains("CHARACTER SET utf8mb4", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterTable_rejects_removed_collation_without_resolved_target_default()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterTableOperation
        {
            Name = "ResetCollation",
        };

        operation.OldTable.SetAnnotation(RelationalAnnotationNames.Collation, "utf8mb4_bin");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(RelationalAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterTable_rejects_removed_charset_without_resolved_target_default()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterTableOperation
        {
            Name = "RemovedCharSet",
        };

        operation.OldTable.SetAnnotation(MySqlAnnotationNames.CharSet, "latin1");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(MySqlAnnotationNames.CharSet, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterTable_emits_explicit_storage_engine_transition()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterTableOperation
        {
            Name = "StorageEngineTransition",
        };

        operation.SetAnnotation(MySqlAnnotationNames.StorageEngine, "InnoDB");
        operation.OldTable.SetAnnotation(MySqlAnnotationNames.StorageEngine, "MyISAM");

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Equal("ALTER TABLE `StorageEngineTransition` ENGINE = InnoDB;\n", sql);
    }

    [Fact]
    public void AlterTable_emits_known_collation_together_with_changed_charset()
    {
        // Arrange
        using var context = CreateContext(MySqlServerVersion.MariaDb(new Version(11, 8, 0)));
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterTableOperation
        {
            Name = "SharedCollationTransition",
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");
        operation.SetAnnotation(RelationalAnnotationNames.Collation, "uca1400_ai_ci");
        operation.OldTable.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb3");
        operation.OldTable.SetAnnotation(RelationalAnnotationNames.Collation, "uca1400_ai_ci");

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Equal(
            "ALTER TABLE `SharedCollationTransition` DEFAULT CHARACTER SET = utf8mb4 "
            + "DEFAULT COLLATE = uca1400_ai_ci;\n",
            sql);
    }

    [Fact]
    public void AlterTable_ignores_case_only_table_option_differences()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterTableOperation
        {
            Name = "CaseOnlyTransition",
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "UTF8MB4");
        operation.SetAnnotation(RelationalAnnotationNames.Collation, "UTF8MB4_UNICODE_CI");
        operation.SetAnnotation(MySqlAnnotationNames.StorageEngine, "INNODB");
        operation.OldTable.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");
        operation.OldTable.SetAnnotation(RelationalAnnotationNames.Collation, "utf8mb4_unicode_ci");
        operation.OldTable.SetAnnotation(MySqlAnnotationNames.StorageEngine, "InnoDB");

        // Act
        var commands = generator.Generate([operation], context.Model);

        // Assert
        Assert.Empty(commands);
    }

    [Fact]
    public void AlterTable_rejects_removed_storage_engine_without_explicit_target()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterTableOperation
        {
            Name = "RemovedStorageEngine",
        };

        operation.OldTable.SetAnnotation(MySqlAnnotationNames.StorageEngine, "InnoDB");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(MySqlAnnotationNames.StorageEngine, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AppendTableOptions_accepts_canonical_relational_collation()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();

        // Act
        var operation = CreateTableOperation("CanonicalCollation");
        operation.SetAnnotation(RelationalAnnotationNames.Collation, "utf8mb4_bin");

        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Contains("COLLATE utf8mb4_bin", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void AppendTableOptions_rejects_conflicting_collation_annotations()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();

        // Act
        var operation = CreateTableOperation("ConflictingCollation");
        operation.SetAnnotation(RelationalAnnotationNames.Collation, "utf8mb4_unicode_ci");
        operation.SetAnnotation(MySqlAnnotationNames.Collation, "utf8mb4_bin");

        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(RelationalAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
        Assert.Contains(MySqlAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AppendTableOptions_accepts_valid_storage_engine()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new CreateTableOperation
        {
            Name = "ValidTest",
            Columns =
            {
                new AddColumnOperation
                {
                    Name = "Id",
                    ClrType = typeof(int),
                    ColumnType = "int",
                },
            },
        };

        operation.SetAnnotation(MySqlAnnotationNames.StorageEngine, "InnoDB");

        // Act
        var commands = generator.Generate([operation], context.Model);
        var sql = string.Join("\n", commands.Select(c => c.CommandText));

        // Assert
        Assert.Contains("ENGINE = InnoDB", sql, StringComparison.Ordinal);
    }

    private static CreateTableOperation CreateTableOperation(
        string name
    ) => new()
    {
        Name = name,
        Columns =
        {
            new AddColumnOperation
            {
                Name = "Id",
                ClrType = typeof(int),
                ColumnType = "int",
            },
        },
    };
}
