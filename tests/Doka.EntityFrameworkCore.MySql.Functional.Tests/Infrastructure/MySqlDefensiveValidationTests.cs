namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Tests defensive input validation for SQL grammar tokens and JSON path
/// property-name escaping.
/// </summary>
public sealed partial class MySqlDefensiveValidationTests
{
    [Theory]
    [InlineData("utf8mb4_bin; SELECT 'injected'")]
    [InlineData("utf8mb4_unicode_ci\u00e9")]
    public void ColumnDefinition_rejects_invalid_collation_tokens(
        string collation
    )
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AddColumnOperation
        {
            Table = "DefensiveEntities",
            Name = "Name",
            ClrType = typeof(string),
            ColumnType = "varchar(100)",
            Collation = collation,
        };

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.Contains(RelationalAnnotationNames.Collation, exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(collation, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ColumnDefinition_rejects_blank_collation(
        string collation
    )
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AddColumnOperation
        {
            Table = "DefensiveEntities",
            Name = "Name",
            ClrType = typeof(string),
            ColumnType = "varchar(100)",
            Collation = collation,
        };

        // Act
        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var exception = Record.Exception(() => generator.Generate([operation], context.Model));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact]
    public void ColumnDefinition_accepts_valid_collation_token()
    {
        // Arrange
        using var context = CreateContext();
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var operation = new AddColumnOperation
        {
            Table = "DefensiveEntities",
            Name = "Name",
            ClrType = typeof(string),
            ColumnType = "varchar(100)",
            Collation = "utf8mb4_0900_ai_ci",
        };

        // Act
        var sql = Assert.Single(generator.Generate([operation], context.Model))
            .CommandText;

        // Assert
        Assert.Contains("COLLATE utf8mb4_0900_ai_ci", sql, StringComparison.Ordinal);
    }

    // -- Helpers --

    private static DefensiveContext CreateContext(
        MySqlServerVersion? serverVersion = null
    )
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<DefensiveContext>();
        builder.UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            serverVersion ?? MySqlServerVersion.MySql(new Version(8, 4, 0)));

        return new DefensiveContext(builder.Options);
    }

    private sealed class DefensiveEntity
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class DefensiveContext : DbContext
    {
        public DefensiveContext(
            DbContextOptions<DefensiveContext> options
        ) : base(options) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => modelBuilder.Entity<DefensiveEntity>(e => e.HasKey(x => x.Id));
    }
}
