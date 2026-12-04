namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

/// <summary>
/// Verifies MariaDB application-time and bitemporal contracts against supported live engines.
/// </summary>
[IntegrationDatabaseTest]
public sealed class ApplicationTimeTableIntegrationTests
{
    private const string TableName = "IntBitemporalItems";
    private const string ApplicationPeriodName = "BusinessValidity";
    private const string ApplicationPeriodStartColumnName = "BusinessValidFrom";
    private const string ApplicationPeriodEndColumnName = "BusinessValidTo";
    private const string SystemPeriodStartColumnName = "SystemValidFrom";
    private const string SystemPeriodEndColumnName = "SystemValidTo";

    private static readonly IntegrationDatabaseTarget[] s_applicationTimeTargets =
    [
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ];

    private static readonly DateTime s_initialFrom = new(2026, 1, 1);
    private static readonly DateTime s_updateFrom = new(2026, 4, 1);
    private static readonly DateTime s_deleteFrom = new(2026, 5, 1);
    private static readonly DateTime s_deleteTo = new(2026, 6, 1);
    private static readonly DateTime s_updateTo = new(2026, 7, 1);
    private static readonly DateTime s_initialTo = new(2027, 1, 1);

    /// <summary>Returns one independently reported case per selected engine with application-time support.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedApplicationTimeTargets => s_applicationTimeTargets
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies the bitemporal table declares its application period and overlap-free key.</summary>
    [RequiresDatabaseTargetsTheory(
        [
            IntegrationDatabaseTarget.MariaDb1011,
            IntegrationDatabaseTarget.MariaDb114,
            IntegrationDatabaseTarget.MariaDb118,
            IntegrationDatabaseTarget.MariaDb123,
        ])]
    [MemberData(nameof(SelectedApplicationTimeTargets))]
    public Task Bitemporal_table_declares_the_application_period_and_overlap_free_key(
        string targetName
    ) => WithBitemporalTableAsync(targetName, VerifyPhysicalShapeAsync, CancellationToken.None);

    /// <summary>Verifies the database model factory reads the application-time annotations.</summary>
    [RequiresDatabaseTargetsTheory(
        [
            IntegrationDatabaseTarget.MariaDb1011,
            IntegrationDatabaseTarget.MariaDb114,
            IntegrationDatabaseTarget.MariaDb118,
            IntegrationDatabaseTarget.MariaDb123,
        ])]
    [MemberData(nameof(SelectedApplicationTimeTargets))]
    public Task Database_model_reads_the_application_time_annotations(
        string targetName
    ) => WithBitemporalTableAsync(targetName, VerifyDatabaseModelAsync, CancellationToken.None);

    /// <summary>Verifies the scaffolded context declares the application-time period.</summary>
    [RequiresDatabaseTargetsTheory(
        [
            IntegrationDatabaseTarget.MariaDb1011,
            IntegrationDatabaseTarget.MariaDb114,
            IntegrationDatabaseTarget.MariaDb118,
            IntegrationDatabaseTarget.MariaDb123,
        ])]
    [MemberData(nameof(SelectedApplicationTimeTargets))]
    public Task Scaffolded_context_declares_the_application_time_period(
        string targetName
    ) => WithBitemporalTableAsync(targetName, VerifyScaffoldedContextAsync, CancellationToken.None);

    /// <summary>Verifies updating a portion splits the row at both boundaries of the portion.</summary>
    [RequiresDatabaseTargetsTheory(
        [
            IntegrationDatabaseTarget.MariaDb1011,
            IntegrationDatabaseTarget.MariaDb114,
            IntegrationDatabaseTarget.MariaDb118,
            IntegrationDatabaseTarget.MariaDb123,
        ])]
    [MemberData(nameof(SelectedApplicationTimeTargets))]
    public Task Updating_a_portion_splits_the_row_at_both_boundaries(
        string targetName
    ) => WithBitemporalTableAsync(targetName, VerifyPortionUpdateAsync, CancellationToken.None);

    /// <summary>Verifies deleting a portion splits the affected row at both boundaries of the portion.</summary>
    [RequiresDatabaseTargetsTheory(
        [
            IntegrationDatabaseTarget.MariaDb1011,
            IntegrationDatabaseTarget.MariaDb114,
            IntegrationDatabaseTarget.MariaDb118,
            IntegrationDatabaseTarget.MariaDb123,
        ])]
    [MemberData(nameof(SelectedApplicationTimeTargets))]
    public Task Deleting_a_portion_splits_the_row_at_both_boundaries(
        string targetName
    ) => WithBitemporalTableAsync(targetName, VerifyPortionDeleteAsync, CancellationToken.None);

    /// <summary>Verifies the model-driven drop removes the bitemporal table.</summary>
    [RequiresDatabaseTargetsTheory(
        [
            IntegrationDatabaseTarget.MariaDb1011,
            IntegrationDatabaseTarget.MariaDb114,
            IntegrationDatabaseTarget.MariaDb118,
            IntegrationDatabaseTarget.MariaDb123,
        ])]
    [MemberData(nameof(SelectedApplicationTimeTargets))]
    public Task Dropping_the_bitemporal_table_removes_it(
        string targetName
    ) => WithBitemporalTableAsync(targetName, VerifyDropAsync, CancellationToken.None);

    private static async Task WithBitemporalTableAsync(
        string targetName,
        Func<BitemporalSchema, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        await using var connection = new MySqlConnection(IntegrationTestEnvironment.GetConnectionString(target));
        await connection.OpenAsync(cancellationToken: cancellationToken);
        await CleanupAsync(connection, cancellationToken);

        try
        {
            await using var emptyContext = CreateEmptyContext(target);
            await using var bitemporalContext = CreateBitemporalContext(target);

            await ExecuteOperationsAsync(
                bitemporalContext,
                connection,
                GetDifferences(emptyContext, bitemporalContext),
                cancellationToken);

            await scenario(
                new BitemporalSchema(
                    connection,
                    target,
                    emptyContext,
                    bitemporalContext),
                cancellationToken);
        }
        finally
        {
            // Raw SQL is reserved for failure recovery so a failed assertion
            // cannot leak state into another live integration test.
            await CleanupAsync(connection, CancellationToken.None);
        }
    }

    private static async Task VerifyPhysicalShapeAsync(
        BitemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connection = schema.Connection;
        var hasPeriodCatalog = IntegrationTestEnvironment
            .GetServerVersion(schema.Target)
            .Profile
            .Engine
            .Has(EngineCapability.TemporalPeriodCatalog);

        // Act
        var tableCount = await CountTablesAsync(connection, cancellationToken);
        var tableType = await ExecuteScalarAsync(
            connection,
            """
            SELECT TABLE_TYPE
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @tableName;
            """,
            cancellationToken,
            ("@tableName", TableName));

        var createTableSql = hasPeriodCatalog
            ? null
            : await ReadCreateTableAsync(connection, cancellationToken);

        var periodCount = hasPeriodCatalog
            ? await CountAsync(
                connection,
                """
                SELECT COUNT(*)
                FROM information_schema.PERIODS
                WHERE TABLE_SCHEMA = DATABASE()
                  AND TABLE_NAME = @tableName
                  AND PERIOD = @periodName
                  AND START_COLUMN_NAME = @periodStart
                  AND END_COLUMN_NAME = @periodEnd;
                """,
                cancellationToken,
                ("@tableName", TableName),
                ("@periodName", ApplicationPeriodName),
                ("@periodStart", ApplicationPeriodStartColumnName),
                ("@periodEnd", ApplicationPeriodEndColumnName))
            : (int?)null;

        var periodKeyCount = hasPeriodCatalog
            ? await CountAsync(
                connection,
                """
                SELECT COUNT(*)
                FROM information_schema.KEY_PERIOD_USAGE
                WHERE TABLE_SCHEMA = DATABASE()
                  AND TABLE_NAME = @tableName
                  AND CONSTRAINT_NAME = 'PRIMARY'
                  AND PERIOD_NAME = @periodName;
                """,
                cancellationToken,
                ("@tableName", TableName),
                ("@periodName", ApplicationPeriodName))
            : (int?)null;

        // Assert
        Assert.Equal(1, tableCount);
        Assert.Equal("SYSTEM VERSIONED", tableType);

        if (hasPeriodCatalog)
        {
            Assert.Equal(1, periodCount);
            Assert.Equal(1, periodKeyCount);

            return;
        }

        Assert.NotNull(createTableSql);
        Assert.Contains(
            $"PERIOD FOR `{ApplicationPeriodName}` "
            + $"(`{ApplicationPeriodStartColumnName}`, `{ApplicationPeriodEndColumnName}`)",
            createTableSql,
            StringComparison.Ordinal);

        Assert.Contains(
            $"`{ApplicationPeriodName}` WITHOUT OVERLAPS",
            createTableSql,
            StringComparison.Ordinal);
    }

    private static Task VerifyDatabaseModelAsync(
        BitemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // WHY: The scaffolding services are synchronous; the token only guards entry.
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        using var serviceProvider = ScaffoldingTestServices.CreateDesignTimeServiceProvider();
        using var scope = serviceProvider.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDatabaseModelFactory>();

        // Act
        var databaseModel = factory.Create(
            IntegrationTestEnvironment.GetConnectionString(schema.Target),
            CreateScaffoldingOptions());

        // Assert
        var sourceTable = Assert.Single(databaseModel.Tables);

        Assert.True(
            sourceTable.FindAnnotation(MySqlAnnotationNames.TemporalSourceIsTemporal)
                ?.Value as bool?);

        Assert.True(
            sourceTable.FindAnnotation(MySqlAnnotationNames.IsApplicationTime)
                ?.Value as bool?);

        Assert.Equal(
            ApplicationPeriodName,
            sourceTable.FindAnnotation(MySqlAnnotationNames.ApplicationTimePeriodName)
                ?.Value);

        Assert.Equal(
            ApplicationPeriodStartColumnName,
            sourceTable.FindAnnotation(MySqlAnnotationNames.ApplicationTimePeriodStartColumn)
                ?.Value);

        Assert.Equal(
            ApplicationPeriodEndColumnName,
            sourceTable.FindAnnotation(MySqlAnnotationNames.ApplicationTimePeriodEndColumn)
                ?.Value);

        Assert.True(
            sourceTable.PrimaryKey?.FindAnnotation(MySqlAnnotationNames.ApplicationTimeKeyWithoutOverlaps)
                ?.Value as bool?);

        return Task.CompletedTask;
    }

    private static Task VerifyScaffoldedContextAsync(
        BitemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // WHY: The scaffolding services are synchronous; the token only guards entry.
        cancellationToken.ThrowIfCancellationRequested();

        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(schema.Target);
        using var serviceProvider = ScaffoldingTestServices.CreateDesignTimeServiceProvider();
        using var scope = serviceProvider.CreateScope();
        var scaffolder = scope.ServiceProvider.GetRequiredService<IReverseEngineerScaffolder>();

        // Act
        var scaffoldedModel = scaffolder.ScaffoldModel(
            connectionString,
            CreateScaffoldingOptions(),
            new ModelReverseEngineerOptions(),
            ScaffoldingTestServices.CreateCodeGenerationOptions(
                connectionString,
                contextName: "BitemporalSchemaContext"));

        var contextCode = scaffoldedModel.ContextFile.Code;

        // Assert
        Assert.Contains("tableBuilder.IsTemporal(temporalTableBuilder =>", contextCode);
        Assert.Contains("tableBuilder.HasApplicationTimePeriod(applicationTimeTableBuilder =>", contextCode);
        Assert.Contains($"applicationTimeTableBuilder.HasPeriodName(\"{ApplicationPeriodName}\")", contextCode);
        Assert.Contains(
            $".HasPeriodStart(\"{ApplicationPeriodStartColumnName}\")",
            contextCode);

        Assert.Contains($".HasPeriodEnd(\"{ApplicationPeriodEndColumnName}\")", contextCode);
        Assert.Contains($".HasColumnName(\"{ApplicationPeriodStartColumnName}\")", contextCode);
        Assert.Contains($".HasColumnName(\"{ApplicationPeriodEndColumnName}\")", contextCode);
        Assert.Contains(".UseWithoutOverlaps()", contextCode);

        return Task.CompletedTask;
    }

    private static DatabaseModelFactoryOptions CreateScaffoldingOptions() => new([TableName], Array.Empty<string>());

    private static async Task VerifyPortionUpdateAsync(
        BitemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await SeedOriginalRowAsync(schema.Target, cancellationToken);
        await using var updateContext = CreateBitemporalContext(schema.Target);

        // Act
        _ = await updateContext
            .Items
            .ForPortionOf(s_updateFrom, s_updateTo)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.Name, "updated"),
                cancellationToken: cancellationToken);

        var rows = await ReadRowsAsync(schema.Target, cancellationToken);

        // Assert
        Assert.Equal(
            [
                new ExpectedRow("original", s_initialFrom, s_updateFrom),
                new ExpectedRow("updated", s_updateFrom, s_updateTo),
                new ExpectedRow("original", s_updateTo, s_initialTo),
            ],
            rows);
    }

    private static async Task VerifyPortionDeleteAsync(
        BitemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await SeedOriginalRowAsync(schema.Target, cancellationToken);

        await using (var updateContext = CreateBitemporalContext(schema.Target))
        {
            _ = await updateContext
                .Items
                .ForPortionOf(s_updateFrom, s_updateTo)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(item => item.Name, "updated"),
                    cancellationToken: cancellationToken);
        }

        await using var deleteContext = CreateBitemporalContext(schema.Target);

        // Act
        _ = await deleteContext
            .Items
            .ForPortionOf(s_deleteFrom, s_deleteTo)
            .ExecuteDeleteAsync(cancellationToken: cancellationToken);

        var rows = await ReadRowsAsync(schema.Target, cancellationToken);

        // Assert
        // WHY: MariaDB splits the affected row at both delete boundaries. Checking
        // all four surviving portions proves that the provider emitted native
        // FOR PORTION OF semantics instead of approximating them with a filter.
        Assert.Equal(
            [
                new ExpectedRow("original", s_initialFrom, s_updateFrom),
                new ExpectedRow("updated", s_updateFrom, s_deleteFrom),
                new ExpectedRow("updated", s_deleteTo, s_updateTo),
                new ExpectedRow("original", s_updateTo, s_initialTo),
            ],
            rows);
    }

    private static async Task VerifyDropAsync(
        BitemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Act
        await ExecuteOperationsAsync(
            schema.EmptyContext,
            schema.Connection,
            GetDifferences(schema.BitemporalContext, schema.EmptyContext),
            cancellationToken);

        var tableCount = await CountTablesAsync(schema.Connection, cancellationToken);

        // Assert
        Assert.Equal(0, tableCount);
    }

    private static async Task SeedOriginalRowAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        await using var seedContext = CreateBitemporalContext(target);

        seedContext.Items.Add(
            new BitemporalItem
            {
                Id = 1,
                Name = "original",
                BusinessValidFrom = s_initialFrom,
                BusinessValidTo = s_initialTo,
            });

        await seedContext.SaveChangesAsync(cancellationToken: cancellationToken);
    }

    private static async Task<List<ExpectedRow>> ReadRowsAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        await using var context = CreateBitemporalContext(target);

        return await context
            .Items
            .AsNoTracking()
            .OrderBy(item => item.BusinessValidFrom)
            .Select(item => new ExpectedRow(item.Name, item.BusinessValidFrom, item.BusinessValidTo))
            .ToListAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Executes the operations with the caller's cancellation token.</summary>
    /// <param name="context">The context supplying the migration generator and design-time model.</param>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="operations">The ordered migration operations to generate and execute.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task ExecuteOperationsAsync(
        DbContext context,
        MySqlConnection connection,
        IReadOnlyList<MigrationOperation> operations,
        CancellationToken cancellationToken
    )
    {
        var generator = context.GetService<IMigrationsSqlGenerator>();
        var model = context.GetService<IDesignTimeModel>()
            .Model;

        foreach (var migrationCommand in generator.Generate(operations, model))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = migrationCommand.CommandText;
            _ = await command.ExecuteNonQueryAsync(cancellationToken: cancellationToken);
        }
    }

    private static IReadOnlyList<MigrationOperation> GetDifferences(
        DbContext source,
        DbContext target
    )
    {
        var sourceModel = source
            .GetService<IDesignTimeModel>()
            .Model
            .GetRelationalModel();

        var targetModel = target
            .GetService<IDesignTimeModel>()
            .Model
            .GetRelationalModel();

        return target
            .GetService<IMigrationsModelDiffer>()
            .GetDifferences(sourceModel, targetModel);
    }

    private static BitemporalContext CreateBitemporalContext(
        IntegrationDatabaseTarget target
    )
    {
        var options = IntegrationTestDbContextOptions
            .Create<BitemporalContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target))
            .Options;

        return new BitemporalContext(options);
    }

    private static EmptyApplicationTimeContext CreateEmptyContext(
        IntegrationDatabaseTarget target
    )
    {
        var options = IntegrationTestDbContextOptions
            .Create<EmptyApplicationTimeContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target))
            .Options;

        return new EmptyApplicationTimeContext(options);
    }

    /// <summary>Counts the tables in the current database.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static Task<int> CountTablesAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    ) => CountAsync(
        connection,
        """
        SELECT COUNT(*)
        FROM information_schema.TABLES
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = @tableName;
        """,
        cancellationToken,
        ("@tableName", TableName));

    /// <summary>Reads the create table from the current database.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<string> ReadCreateTableAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SET STATEMENT sql_mode = '', sql_quote_show_create = 1 "
            + $"FOR SHOW CREATE TABLE `{TableName}`;";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken: cancellationToken);

        Assert.True(await reader.ReadAsync(cancellationToken));

        return reader.GetString(1);
    }

    /// <summary>Reads a count using a parameterized SQL command.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="commandText">The SQL command text to execute.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    /// <param name="parameters">The named parameter values bound to the scalar command.</param>
    private static async Task<int> CountAsync(
        MySqlConnection connection,
        string commandText,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters
    ) => Convert.ToInt32(
        await ExecuteScalarAsync(connection, commandText, cancellationToken, parameters),
        CultureInfo.InvariantCulture);

    /// <summary>Executes the scalar with the caller's cancellation token.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="commandText">The SQL command text to execute.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    /// <param name="parameters">The named parameter values bound to the scalar command.</param>
    private static async Task<object?> ExecuteScalarAsync(
        MySqlConnection connection,
        string commandText,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return await command.ExecuteScalarAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Removes integration tables using the caller's cancellation policy.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task CleanupAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP TABLE IF EXISTS `{TableName}`;";
        _ = await command.ExecuteNonQueryAsync(cancellationToken: cancellationToken);
    }

    private sealed record BitemporalSchema(
        MySqlConnection Connection,
        IntegrationDatabaseTarget Target,
        EmptyApplicationTimeContext EmptyContext,
        BitemporalContext BitemporalContext
    );

    private sealed record ExpectedRow(
        string Name,
        DateTime From,
        DateTime To
    );

    private sealed class BitemporalItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public DateTime BusinessValidFrom { get; set; }

        public DateTime BusinessValidTo { get; set; }
    }

    private sealed class BitemporalContext : DbContext
    {
        public BitemporalContext(
            DbContextOptions<BitemporalContext> options
        ) : base(options) { }

        public DbSet<BitemporalItem> Items => Set<BitemporalItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => modelBuilder.Entity<BitemporalItem>(entity =>
        {
            entity.ToTable(
                TableName,
                table => table.IsBitemporal(
                    systemTime =>
                    {
                        systemTime.HasPeriodStart(SystemPeriodStartColumnName);
                        systemTime.HasPeriodEnd(SystemPeriodEndColumnName);
                    },
                    applicationTime =>
                    {
                        applicationTime.HasPeriodName(ApplicationPeriodName);
                        applicationTime
                            .HasPeriodStart(item => item.BusinessValidFrom)
                            .HasColumnName(ApplicationPeriodStartColumnName);

                        applicationTime
                            .HasPeriodEnd(item => item.BusinessValidTo)
                            .HasColumnName(ApplicationPeriodEndColumnName);
                    }));

            entity
                .HasKey(item => item.Id)
                .UseWithoutOverlaps();

            entity
                .Property(item => item.Name)
                .HasMaxLength(64);
        });
    }

    private sealed class EmptyApplicationTimeContext : DbContext
    {
        public EmptyApplicationTimeContext(
            DbContextOptions<EmptyApplicationTimeContext> options
        ) : base(options) { }
    }
}
