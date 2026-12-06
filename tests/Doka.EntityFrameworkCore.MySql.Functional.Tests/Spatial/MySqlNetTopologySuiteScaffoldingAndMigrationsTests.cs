namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Verifies the spatial migrations, scaffolding, and diagnostics contract.
/// </summary>
public sealed partial class MySqlNetTopologySuiteScaffoldingAndMigrationsTests
{
    /// <summary>
    /// Verifies that spatial reverse engineering preserves the optional-package requirement,
    /// the SRID contract, and the spatial-index DSL when the package is active.
    /// </summary>
    [Fact]
    public void Reverse_engineering_with_the_optional_spatial_package_scaffolds_the_spatial_contract()
    {
        // Arrange
        var databaseModel = CreateSpatialDatabaseModel();

        // Act
        var scaffoldedModel = ScaffoldModel(
            databaseModel,
            detectedServerVersionText: "8.4.6",
            includeNetTopologySuite: true);

        // Assert
        Assert.Contains("UseNetTopologySuite()", scaffoldedModel.ContextFile.Code, StringComparison.Ordinal);
        Assert.Contains("HasSrid(4326)", scaffoldedModel.ContextFile.Code, StringComparison.Ordinal);
        Assert.Contains("IsSpatial()", scaffoldedModel.ContextFile.Code, StringComparison.Ordinal);
        Assert.Contains(
            "Point",
            scaffoldedModel.AdditionalFiles.Single()
                .Code,
            StringComparison.Ordinal);

        Assert.Contains(
            "Location",
            scaffoldedModel.AdditionalFiles.Single()
                .Code,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that spatial reverse engineering emits a warning and skips spatial artifacts
    /// when the optional package is not active in the design-time graph.
    /// </summary>
    [Fact]
    public void Reverse_engineering_without_the_optional_spatial_package_warns_and_skips_spatial_artifacts()
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));

        var databaseModel = CreateSpatialDatabaseModel();

        // Act
        var scaffoldedModel = ScaffoldModel(
            databaseModel,
            detectedServerVersionText: "8.4.6",
            includeNetTopologySuite: false,
            loggerFactory: loggerFactory);

        // Assert
        Assert.DoesNotContain("UseNetTopologySuite()", scaffoldedModel.ContextFile.Code, StringComparison.Ordinal);
        Assert.DoesNotContain("HasSrid(", scaffoldedModel.ContextFile.Code, StringComparison.Ordinal);
        Assert.DoesNotContain("IsSpatial()", scaffoldedModel.ContextFile.Code, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "Point",
            scaffoldedModel.AdditionalFiles.Single()
                .Code,
            StringComparison.Ordinal);

        Assert.Contains(
            "public int Id { get; set; }",
            scaffoldedModel.AdditionalFiles.Single()
                .Code,
            StringComparison.Ordinal);

        var warningEntry = Assert.Single(
            sink.Entries,
            entry => entry.EventId.Id == MySqlEventId.MissingSpatialPackageDuringScaffolding.Id);

        Assert.Equal(LogLevel.Warning, warningEntry.LogLevel);
        Assert.Equal(MySqlLoggerCategory.Scaffolding, warningEntry.Category);
        Assert.Contains("optional", warningEntry.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies that a shared design-time service provider isolates all mutable scaffolding
    /// metadata between concurrent operations and consumes that metadata after code generation.
    /// </summary>
    [Fact]
    public async Task Concurrent_reverse_engineering_isolates_server_and_spatial_state()
    {
        // Arrange
        using var databaseModelBoundary = new Barrier(2);
        using var providerCodeBoundary = new Barrier(2);
        await using var serviceProvider = CreateConcurrentDesignTimeServiceProvider(
            databaseModelBoundary,
            providerCodeBoundary);

        // Act
        // WHY: Both actors block at synchronous barriers, so each needs independent
        // execution capacity even when the shared thread pool is busy. Neither actor
        // may be canceled before starting; Task.WhenAll drains both owned operations.
        var mySqlTask = Task.Factory.StartNew(
            () => ScaffoldAndAssertStateConsumed(

                // WHY: Task.WhenAll below drains both tasks before the service provider is disposed.
                // ReSharper disable once AccessToDisposedClosure
                serviceProvider,
                "Server=localhost;Database=spatial_mysql;User ID=root;Password=secret;"),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        var mariaDbTask = Task.Factory.StartNew(
            () => ScaffoldAndAssertStateConsumed(

                // WHY: Task.WhenAll below drains both tasks before the service provider is disposed.
                // ReSharper disable once AccessToDisposedClosure
                serviceProvider,
                "Server=localhost;Database=plain_mariadb;User ID=root;Password=secret;"),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

        var results = await Task.WhenAll(mySqlTask, mariaDbTask);
        var mySqlCode = results[0].ContextFile.Code;
        var mariaDbCode = results[1].ContextFile.Code;

        // Assert
        Assert.Contains(
            "MySqlServerVersion.MySql(new System.Version(8, 4, 6))",
            mySqlCode,
            StringComparison.Ordinal);

        Assert.Contains("UseNetTopologySuite()", mySqlCode, StringComparison.Ordinal);
        Assert.DoesNotContain("MariaDb(", mySqlCode, StringComparison.Ordinal);

        Assert.Contains(
            "MySqlServerVersion.MariaDb(new System.Version(11, 8, 2))",
            mariaDbCode,
            StringComparison.Ordinal);

        Assert.DoesNotContain("UseNetTopologySuite()", mariaDbCode, StringComparison.Ordinal);
        Assert.DoesNotContain("MySqlServerVersion.MySql(", mariaDbCode, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that both ordinary failures and cancellation remove partially written
    /// scaffolding state before control returns to the caller.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Failed_or_cancelled_reverse_engineering_releases_operation_state(
        bool cancel
    )
    {
        // Arrange
        const string connectionString =
            "Server=localhost;Database=failing_operation;User ID=root;Password=secret;";

        using var serviceProvider = CreateFailingDesignTimeServiceProvider(cancel);

        // Act
        // WHY: Record.Exception invokes this callback synchronously before the captured resource is disposed.
        // ReSharper disable once AccessToDisposedClosure
        var exception = Record.Exception(() => ScaffoldModel(serviceProvider, connectionString));

        // Assert
        if (cancel)
        {
            Assert.IsType<OperationCanceledException>(exception);
        }
        else
        {
            Assert.IsType<InvalidOperationException>(exception);
        }

        AssertNoActiveScaffoldingState(serviceProvider, connectionString);
    }

    private static DbContextOptions<TContext> CreateOptions<TContext>(
        bool isMariaDb,
        ILoggerFactory? loggerFactory = null
    )
        where TContext : DbContext
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<TContext>();
        var serverVersion = isMariaDb
            ? MySqlServerVersion.MariaDb(new Version(11, 8, 0))
            : MySqlServerVersion.MySql(new Version(8, 4, 0));

        if (loggerFactory is not null)
        {
            builder.UseLoggerFactory(loggerFactory);
        }

        builder.UseMySql(
            "Server=localhost;Database=phase3;User ID=root;Password=password;",
            serverVersion,
            options => options.UseNetTopologySuite());

        return builder.Options;
    }

    private static ScaffoldedModel ScaffoldModel(
        DatabaseModel databaseModel,
        string detectedServerVersionText,
        bool includeNetTopologySuite,
        ILoggerFactory? loggerFactory = null
    )
    {
        using var serviceProvider = CreateDesignTimeServiceProvider(
            databaseModel,
            detectedServerVersionText,
            includeNetTopologySuite,
            loggerFactory);

        return ScaffoldModel(
            serviceProvider,
            "Server=localhost;Database=phase3;User ID=root;Password=secret;");
    }

    private static ScaffoldedModel ScaffoldModel(
        ServiceProvider serviceProvider,
        string connectionString
    )
    {
        using var scope = serviceProvider.CreateScope();
        var scaffolder = scope.ServiceProvider.GetRequiredService<IReverseEngineerScaffolder>();

        return scaffolder.ScaffoldModel(
            connectionString,
            new DatabaseModelFactoryOptions(Array.Empty<string>(), Array.Empty<string>()),
            new ModelReverseEngineerOptions(),
            new ModelCodeGenerationOptions
            {
                ContextName = "SpatialReverseDbContext",
                ContextNamespace = "Phase3.Scaffolding",
                ModelNamespace = "Phase3.Scaffolding.Models",
                RootNamespace = "Phase3.Scaffolding",
                Language = "C#",
                ContextDir = "Generated",
                ProjectDir = "Generated",
                ConnectionString = connectionString,
                SuppressConnectionStringWarning = true,
                UseNullableReferenceTypes = true,
            });
    }

    private static ScaffoldedModel ScaffoldAndAssertStateConsumed(
        ServiceProvider serviceProvider,
        string connectionString
    )
    {
        var scaffoldedModel = ScaffoldModel(serviceProvider, connectionString);

        AssertNoActiveScaffoldingState(serviceProvider, connectionString);

        return scaffoldedModel;
    }

    private static void AssertNoActiveScaffoldingState(
        ServiceProvider serviceProvider,
        string connectionString
    )
    {
        var codeGenerator = serviceProvider.GetRequiredService<IProviderConfigurationCodeGenerator>();

        var exception =
            Assert.Throws<InvalidOperationException>(() => codeGenerator.GenerateUseProvider(connectionString));

        Assert.Contains(
            "No MySQL scaffolding operation is active",
            exception.Message,
            StringComparison.Ordinal);
    }

    private sealed class EmptySpatialContext : DbContext
    {
        public EmptySpatialContext(
            DbContextOptions options
        ) : base(options) { }
    }
}
