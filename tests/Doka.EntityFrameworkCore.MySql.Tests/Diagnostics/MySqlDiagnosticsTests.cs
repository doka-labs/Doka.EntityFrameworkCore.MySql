namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>
/// Covers the first diagnostics and logging baseline for the provider.
/// </summary>
public sealed class MySqlDiagnosticsTests
{
    /// <summary>
    /// Verifies invalid configuration logging uses bounded fields only.
    /// </summary>
    [Fact]
    public void Invalid_configuration_logging_uses_bounded_fields_only()
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        var optionsBuilder = new DbContextOptionsBuilder();
        var extension = new MySqlOptionsExtension().WithConnectionString(
            "Server=localhost;Database=doka;User ID=root;Password=super-secret;");

        optionsBuilder.UseLoggerFactory(loggerFactory);

        void Act() => extension.Validate(optionsBuilder.Options);

        // Act
        var recordedException = Record.Exception(Act);

        // Assert
        var exception = Assert.IsType<InvalidOperationException>(recordedException);
        Assert.Equal("A MySQL server version must be configured.", exception.Message);
        var entry = Assert.Single(sink.Entries);
        Assert.Equal(MySqlEventId.InvalidConfiguration.Id, entry.EventId.Id);
        Assert.Equal(LogLevel.Error, entry.LogLevel);
        Assert.Equal(MySqlLoggerCategory.Configuration, entry.Category);
        Assert.Equal(
            MySqlConfigurationFailureReason.MissingServerVersion,
            entry.State["Reason"]);

        Assert.Equal("ConnectionString", entry.State["ConnectionPath"]);
        Assert.DoesNotContain("Server=", entry.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Database=", entry.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("User ID=", entry.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Password=", entry.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("super-secret", entry.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies connection contract failure logging uses bounded fields only.
    /// </summary>
    [Fact]
    public void Connection_contract_failure_logging_uses_bounded_fields_only()
    {
        // Arrange
        const string secret = "connection-contract-secret";
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));

        var optionsBuilder = new DbContextOptionsBuilder();
        optionsBuilder.UseLoggerFactory(loggerFactory);
        optionsBuilder.UseMySql(
            $"Server=localhost;Database=doka;User ID=root;Password={secret};UseAffectedRows=true;",
            MySqlServerVersion.MySql(new Version(8, 4, 0)));

        using var context = new DbContext(optionsBuilder.Options);

        // WHY: This expression is built and evaluated inside the method, before the using scope of the
        // captured resource ends.
        // ReSharper disable once AccessToDisposedClosure
        void Act() => _ = context.GetService<IRelationalConnection>();

        // Act
        var recordedException = Record.Exception(Act);

        // Assert
        var exception = Assert.IsType<MySqlConnectionContractException>(recordedException);
        var entry = Assert.Single(
            sink.Entries,
            candidate => candidate.EventId.Id == MySqlEventId.InvalidConfiguration.Id);

        Assert.Equal(
            MySqlConfigurationFailureReason.ChangedRowSemanticsUnsupported,
            entry.State["Reason"]);

        Assert.Equal("ConnectionString", entry.State["ConnectionPath"]);
        Assert.DoesNotContain(secret, exception.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(secret, entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Password", entry.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies borrowed connection contract failure logging uses bounded fields only.
    /// </summary>
    [Fact]
    public void Borrowed_connection_contract_failure_logging_uses_bounded_fields_only()
    {
        // Arrange
        const string secret = "borrowed-connection-secret";
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));

        var optionsBuilder = new DbContextOptionsBuilder();
        using var connection = new MySqlConnection(
            $"Server=borrowed-host;Database=borrowed-db;User ID=borrowed-user;Password={secret};"
            + "GuidFormat=Char36;");

        optionsBuilder.UseLoggerFactory(loggerFactory);

        void Act() => optionsBuilder.UseMySql(

            // WHY: This expression is built and evaluated inside the method, before the using scope of the
            // captured resource ends.
            // ReSharper disable once AccessToDisposedClosure
            connection,
            MySqlServerVersion.MySql(new Version(8, 4, 0)));

        // Act
        var recordedException = Record.Exception(Act);

        // Assert
        var exception = Assert.IsType<MySqlConnectionContractException>(recordedException);
        var entry = Assert.Single(
            sink.Entries,
            candidate => candidate.EventId.Id == MySqlEventId.InvalidConfiguration.Id);

        Assert.Equal(
            MySqlConfigurationFailureReason.GuidTransportIncompatible,
            entry.State["Reason"]);

        Assert.Equal(nameof(DbConnection), entry.State["ConnectionPath"]);
        Assert.DoesNotContain(secret, exception.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(secret, entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("borrowed-host", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("borrowed-db", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("borrowed-user", entry.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that schema-unsupported diagnostics use EF Core's model-validation category
    /// without exposing schema or object names.
    /// </summary>
    [Fact]
    public void Schema_unsupported_logging_uses_the_model_validation_category()
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        var logger = loggerFactory.CreateLogger(DbLoggerCategory.Model.Validation.Name);

        // Act
        MySqlLoggerMessages.SchemaUnsupported(
            logger,
            "Model",
            "schema unsupported",
            "remove the schema");

        // Assert
        var entry = Assert.Single(sink.Entries);
        Assert.Equal(DbLoggerCategory.Model.Validation.Name, entry.Category);
        Assert.Equal(LogLevel.Error, entry.LogLevel);
        Assert.DoesNotContain("ScopeName", entry.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that server-version resolution emits a structured provider event.
    /// </summary>
    [Fact]
    public void Server_version_resolution_logging_uses_the_configuration_category()
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        var builder = new DbContextOptionsBuilder();
        var singletonOptions = new MySqlSingletonOptions();
        var serverVersion = MySqlServerVersion.MariaDb(new Version(11, 8, 0));
        builder.UseLoggerFactory(loggerFactory);
        builder.UseMySql("Server=localhost;Database=doka;User ID=root;Password=password;", serverVersion);

        // Act
        singletonOptions.Initialize(builder.Options);

        // Assert
        var entry = Assert.Single(sink.Entries);
        Assert.Equal(MySqlEventId.ServerVersionResolved.Id, entry.EventId.Id);
        Assert.Equal(LogLevel.Information, entry.LogLevel);
        Assert.Equal(MySqlLoggerCategory.Configuration, entry.Category);
        Assert.Contains("MariaDB", entry.Message, StringComparison.Ordinal);
        Assert.Contains("11.8.0", entry.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that keyed/indexed max-length diagnostics use EF Core's model-validation category.
    /// </summary>
    [Fact]
    public void Keyed_or_indexed_max_length_validation_uses_the_model_validation_category()
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        var logger = loggerFactory.CreateLogger(DbLoggerCategory.Model.Validation.Name);

        // Act
        MySqlLoggerMessages.KeyOrIndexMaxLengthRequired(
            logger,
            "Entity",
            "Code",
            "text");

        // Assert
        var entry = Assert.Single(sink.Entries);
        Assert.Equal(DbLoggerCategory.Model.Validation.Name, entry.Category);
        Assert.Equal(LogLevel.Error, entry.LogLevel);
        Assert.Contains("explicit max length", entry.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Entity", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Code", entry.Message, StringComparison.Ordinal);
        Assert.Matches("^[0-9a-f]{16}$", Assert.IsType<string>(entry.State["ObjectScopeId"]));
    }

    /// <summary>
    /// Verifies that implicit decimal precision diagnostics use EF Core's model-validation category.
    /// </summary>
    [Fact]
    public void Implicit_decimal_precision_warning_uses_the_model_validation_category()
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        var logger = loggerFactory.CreateLogger(DbLoggerCategory.Model.Validation.Name);

        // Act
        MySqlLoggerMessages.ImplicitDecimalPrecisionDefaulted(
            logger,
            "Entity",
            "Amount",
            defaultPrecision: 18,
            defaultScale: 2);

        // Assert
        var entry = Assert.Single(sink.Entries);
        Assert.Equal(DbLoggerCategory.Model.Validation.Name, entry.Category);
        Assert.Equal(LogLevel.Warning, entry.LogLevel);
        Assert.Equal(18, entry.State["DefaultPrecision"]);
        Assert.Equal(2, entry.State["DefaultScale"]);
        Assert.DoesNotContain("Entity", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Amount", entry.Message, StringComparison.Ordinal);
        Assert.Matches("^[0-9a-f]{16}$", Assert.IsType<string>(entry.State["ObjectScopeId"]));
    }

    /// <summary>
    /// Verifies that the provider always uses the logging execution-strategy wrapper for operability diagnostics.
    /// </summary>
    [Fact]
    public void Provider_uses_the_logging_execution_strategy_wrapper_for_operability_diagnostics()
    {
        // Arrange
        using var context = new DiagnosticsContext(CreateOptions());

        // Act
        var strategy = context.Database.CreateExecutionStrategy();

        // Assert
        Assert.IsType<MySqlLoggingExecutionStrategy>(strategy);
    }

    private static DbContextOptions<DiagnosticsContext> CreateOptions()
    {
        var optionsBuilder = new DbContextOptionsBuilder<DiagnosticsContext>();

        optionsBuilder.UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            MySqlServerVersion.MySql(new Version(8, 4, 0)),
            options => options.EnableRetryOnFailure(maxRetryCount: 2, maxRetryDelay: TimeSpan.FromMilliseconds(1)));

        return optionsBuilder.Options;
    }

    private sealed class DiagnosticsContext : DbContext
    {
        public DiagnosticsContext(
            DbContextOptions<DiagnosticsContext> options
        ) : base(options) { }
    }
}
