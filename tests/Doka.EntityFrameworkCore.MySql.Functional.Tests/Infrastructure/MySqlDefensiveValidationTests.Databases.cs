namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlDefensiveValidationTests
{
    [Fact]
    public void AlterDatabase_rejects_charset_with_injection()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation();
        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4; DROP DATABASE test");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(MySqlAnnotationNames.CharSet, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterDatabase_accepts_valid_charset()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation();
        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Equal("ALTER DATABASE CHARACTER SET = utf8mb4;\n", sql);
    }

    [Fact]
    public void AlterDatabase_accepts_valid_collation_without_charset()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = "utf8mb4_unicode_ci",
        };

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Equal("ALTER DATABASE COLLATE = utf8mb4_unicode_ci;\n", sql);
    }

    [Fact]
    public void AlterDatabase_accepts_compatible_charset_and_collation()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = "utf8mb4_unicode_ci",
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Equal(
            "ALTER DATABASE CHARACTER SET = utf8mb4 COLLATE = utf8mb4_unicode_ci;\n",
            sql);
    }

    [Fact]
    public void AlterDatabase_accepts_shared_mariadb_uca1400_collation_for_unicode_charset()
    {
        // Arrange
        using var context = CreateContext(MySqlServerVersion.MariaDb(new Version(11, 8, 0)));
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = "uca1400_ai_ci",
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Equal(
            "ALTER DATABASE CHARACTER SET = utf8mb4 COLLATE = uca1400_ai_ci;\n",
            sql);
    }

    [Fact]
    public void AlterDatabase_rejects_mariadb_only_shared_collation_for_mysql()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = "uca1400_ai_ci",
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(RelationalAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AlterDatabase_rejects_blank_collation(
        string collation
    )
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = collation,
        };

        // Act
        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var failure = Record.Exception(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.IsType<ArgumentException>(failure);
    }

    [Fact]
    public void AlterDatabase_rejects_collation_with_injection()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = "utf8mb4_unicode_ci; DROP DATABASE test",
        };

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(RelationalAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(operation.Collation, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterDatabase_rejects_incompatible_charset_and_collation()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = "latin1_swedish_ci",
        };

        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(MySqlAnnotationNames.CharSet, exception.Message, StringComparison.Ordinal);
        Assert.Contains(RelationalAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterDatabase_rejects_table_collation_annotation()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation
        {
            Collation = "utf8mb4_unicode_ci",
        };

        operation.SetAnnotation(MySqlAnnotationNames.Collation, "utf8mb4_unicode_ci");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(nameof(AlterDatabaseOperation.Collation), exception.Message, StringComparison.Ordinal);
        Assert.Contains(MySqlAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterDatabase_rejects_non_string_charset_annotation()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation();
        operation.SetAnnotation(MySqlAnnotationNames.CharSet, 42);

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(MySqlAnnotationNames.CharSet, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterDatabase_without_database_options_emits_no_command()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();

        // Act
        var commands = generator.Generate([new AlterDatabaseOperation()], context.Model);

        // Assert
        Assert.Empty(commands);
    }

    [Fact]
    public void AlterDatabase_rejects_removing_last_explicit_database_default()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation { OldDatabase = { Collation = "utf8mb4_bin" } };

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains("explicit target value", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AlterDatabase_accepts_explicit_charset_replacing_old_collation()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AlterDatabaseOperation();
        operation.SetAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");
        operation.OldDatabase.Collation = "utf8mb4_bin";

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Equal("ALTER DATABASE CHARACTER SET = utf8mb4;\n", sql);
    }
}
