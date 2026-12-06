namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class TemporalTableIntegrationTests
{
    private static async Task WithSchemaAsync(
        string targetName,
        SchemaState state,
        Func<TemporalSchema, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        await using var connection = new MySqlConnection(IntegrationTestEnvironment.GetBaseConnectionString(target));
        await connection.OpenAsync(cancellationToken: cancellationToken);
        await CleanupAsync(connection, cancellationToken);

        try
        {
            await using var emptyContext = CreateEmptyContext(target);
            await using var nonTemporalContext = CreateNonTemporalContext(target);
            await using var temporalContext = CreateTemporalContext(target);
            var schema = new TemporalSchema(
                connection,
                target,
                emptyContext,
                nonTemporalContext,
                temporalContext);

            await MigrateToAsync(schema, state, cancellationToken);
            await scenario(schema, cancellationToken);
        }
        finally
        {
            // This cleanup is only failure recovery. All contract DDL is
            // generated from the EF model by the provider under test.
            await CleanupAsync(connection, CancellationToken.None);
        }
    }

    private static async Task MigrateToAsync(
        TemporalSchema schema,
        SchemaState state,
        CancellationToken cancellationToken
    )
    {
        if (state == SchemaState.Empty)
        {
            return;
        }

        if (state == SchemaState.Temporal)
        {
            await MigrateAsync(schema, schema.EmptyContext, schema.TemporalContext, cancellationToken);

            return;
        }

        await MigrateAsync(schema, schema.EmptyContext, schema.NonTemporalContext, cancellationToken);

        if (state == SchemaState.NonTemporal)
        {
            return;
        }

        await MigrateAsync(schema, schema.NonTemporalContext, schema.TemporalContext, cancellationToken);

        if (state == SchemaState.NonTemporalAfterTransition)
        {
            await MigrateAsync(schema, schema.TemporalContext, schema.NonTemporalContext, cancellationToken);
        }
    }

    private static Task MigrateAsync(
        TemporalSchema schema,
        DbContext source,
        DbContext target,
        CancellationToken cancellationToken
    ) => ExecuteOperationsAsync(
        target,
        schema.Connection,
        GetDifferences(source, target),
        cancellationToken);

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

    private static TemporalContext CreateTemporalContext(
        IntegrationDatabaseTarget target,
        params IInterceptor[] interceptors
    )
    {
        Assert.Equal(
            TestDatabaseName,
            new MySqlConnectionStringBuilder(IntegrationTestEnvironment.GetBaseConnectionString(target)).Database);

        var optionsBuilder = IntegrationTestDbContextOptions
            .Create<TemporalContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetBaseConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target));

        if (interceptors.Length > 0)
        {
            optionsBuilder.AddInterceptors(interceptors);
        }

        return new TemporalContext(optionsBuilder.Options);
    }

    private static NonTemporalContext CreateNonTemporalContext(
        IntegrationDatabaseTarget target
    )
    {
        var options = IntegrationTestDbContextOptions
            .Create<NonTemporalContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetBaseConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target))
            .Options;

        return new NonTemporalContext(options);
    }

    private static EmptyTemporalContext CreateEmptyContext(
        IntegrationDatabaseTarget target
    )
    {
        var options = IntegrationTestDbContextOptions
            .Create<EmptyTemporalContext>()
            .UseMySql(
                IntegrationTestEnvironment.GetBaseConnectionString(target),
                IntegrationTestEnvironment.GetServerVersion(target))
            .Options;

        return new EmptyTemporalContext(options);
    }

    private static bool IsMySql(
        IntegrationDatabaseTarget target
    ) => !IntegrationTestEnvironment.GetServerVersion(target)
        .IsMariaDb;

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
    )
    {
        return Convert.ToInt32(
            await ExecuteScalarAsync(connection, commandText, cancellationToken, parameters),
            CultureInfo.InvariantCulture);
    }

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

        foreach (var parameter in parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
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
        await using var sourceCommand = connection.CreateCommand();
        sourceCommand.CommandText = $"DROP TABLE IF EXISTS `{TableName}`;";
        _ = await sourceCommand.ExecuteNonQueryAsync(cancellationToken: cancellationToken);

        await using var historyCommand = connection.CreateCommand();
        historyCommand.CommandText = $"DROP TABLE IF EXISTS `{HistoryTableName}`;";
        _ = await historyCommand.ExecuteNonQueryAsync(cancellationToken: cancellationToken);
    }

    private static void ConfigureTemporalItem(
        ModelBuilder modelBuilder,
        bool temporal
    )
    {
        modelBuilder.Entity<TemporalItem>(entity =>
        {
            if (temporal)
            {
                entity.ToTable(
                    TableName,
                    table => table.IsTemporal(temporalTable =>
                    {
                        temporalTable.UseHistoryTable(HistoryTableName, TestDatabaseName);
                        temporalTable.HasPeriodStart(PeriodStartColumnName);
                        temporalTable.HasPeriodEnd(PeriodEndColumnName);
                    }));
            }
            else
            {
                entity.ToTable(TableName);
            }

            entity.HasKey(item => item.Id);
            entity
                .Property(item => item.Name)
                .HasMaxLength(64)
                .IsConcurrencyToken();
        });
    }

    private sealed class TemporalItem
    {
        public int Id { get; init; }

        public string Name { get; set; } = "";
    }

    private enum SchemaState
    {
        Empty,
        Temporal,
        NonTemporal,
        TemporalAfterTransition,
        NonTemporalAfterTransition,
    }

    private sealed record TemporalSchema(
        MySqlConnection Connection,
        IntegrationDatabaseTarget Target,
        EmptyTemporalContext EmptyContext,
        NonTemporalContext NonTemporalContext,
        TemporalContext TemporalContext
    );

    private sealed class TemporalContext : DbContext
    {
        public TemporalContext(
            DbContextOptions<TemporalContext> options
        ) : base(options) { }

        public DbSet<TemporalItem> Items => Set<TemporalItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => ConfigureTemporalItem(modelBuilder, temporal: true);
    }

    private sealed class NonTemporalContext : DbContext
    {
        public NonTemporalContext(
            DbContextOptions<NonTemporalContext> options
        ) : base(options) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => ConfigureTemporalItem(modelBuilder, temporal: false);
    }

    private sealed class EmptyTemporalContext : DbContext
    {
        public EmptyTemporalContext(
            DbContextOptions<EmptyTemporalContext> options
        ) : base(options) { }
    }
}
