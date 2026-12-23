namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Contains the isolated temporal table and the two model states of one migration.</summary>
public sealed partial class MySqlTemporalMigrationTests
{
    private static TheoryData<string> SelectTargets(
        Func<IntegrationDatabaseTarget, bool> predicate
    )
    {
        var targets = new TheoryData<string>();

        foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
        {
            if (predicate(target))
            {
                targets.Add(target.ToString());
            }
        }

        return targets;
    }

    /// <summary>
    /// Verifies that both tables have the same columns and that a change and a
    /// deletion each leave one row in the history table.
    /// </summary>
    private static async Task AssertHistoryIsWrittenAsync(
        TemporalSchema schema
    )
    {
        Assert.Equal(["DELETE", "INSERT", "UPDATE"], await schema.ReadTriggerEventsAsync(CancellationToken.None));
        Assert.Equal(
            await schema.ReadColumnsAsync(schema.TableName, CancellationToken.None),
            await schema.ReadColumnsAsync(schema.HistoryTableName, CancellationToken.None));

        await schema.ExecuteAsync("DELETE FROM {1};", CancellationToken.None);
        await schema.ExecuteAsync("UPDATE {0} SET `Marker` = `Marker` + 1;", CancellationToken.None);
        await schema.ExecuteAsync("DELETE FROM {0};", CancellationToken.None);

        Assert.Equal(["1", "2"], await schema.ReadHistoryAsync("`Marker`", CancellationToken.None));
    }

    /// <summary>Owns one table that exists in the source model state and removes it on disposal.</summary>
    private sealed class TemporalSchema : IAsyncDisposable
    {
        private readonly MySqlConnection _connection;
        private readonly TemporalMigrationContext _source;
        private readonly TemporalMigrationContext _target;

        private TemporalSchema(
            MySqlConnection connection,
            TemporalMigrationContext source,
            TemporalMigrationContext target
        )
        {
            _connection = connection;
            _source = source;
            _target = target;
        }

        /// <summary>Gets the current table of the target model state.</summary>
        public string TableName => _target.TableName;

        /// <summary>Gets the history table of the target model state.</summary>
        public string HistoryTableName => _target.HistoryTableName;

        public async ValueTask DisposeAsync()
        {
            if (_connection.State == ConnectionState.Open)
            {
                await using var command = _connection.CreateCommand();

                // WHY: Both model states can name the same table, and one DROP TABLE rejects a repeated name.
                command.CommandText = $"DROP TABLE IF EXISTS `{_source.TableName}`, `{_source.HistoryTableName}`; "
                    + $"DROP TABLE IF EXISTS `{TableName}`, `{HistoryTableName}`;";

                await command.ExecuteNonQueryAsync(CancellationToken.None);
            }

            await _source.DisposeAsync();
            await _target.DisposeAsync();
            await _connection.DisposeAsync();
        }

        /// <summary>Creates the table from the source model state and adds one row.</summary>
        /// <param name="targetName">The selected database target.</param>
        /// <param name="source">The table before the migration.</param>
        /// <param name="target">The table after the migration.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public static async Task<TemporalSchema> CreateAsync(
            string targetName,
            TableState source,
            TableState target,
            CancellationToken cancellationToken
        )
        {
            var databaseTarget = Enum.Parse<IntegrationDatabaseTarget>(targetName);
            var connectionString = IntegrationTestEnvironment.GetConnectionString(databaseTarget);
            var prefix = $"temporal_{Guid.NewGuid():N}";
            var connection = new MySqlConnection(connectionString);
            var schema = new TemporalSchema(
                connection,
                CreateContext(databaseTarget, connectionString, prefix, source),
                CreateContext(databaseTarget, connectionString, prefix, target));

            try
            {
                await connection.OpenAsync(cancellationToken);
                await schema.ApplyAsync(source: null, schema._source, editOperations: null, cancellationToken);
                await using var command = connection.CreateCommand();
                command.CommandText =
                    $"INSERT INTO `{schema._source.TableName}` (`Id`, `Marker`, `OldLeft`, `OldRight`) "
                    + "VALUES (1, 1, 10, 20);";

                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch
            {
                await schema.DisposeAsync();
                throw;
            }

            return schema;
        }

        /// <summary>Applies the operations EF Core derives from the source to the target model state.</summary>
        /// <param name="cancellationToken">The token observed during database work.</param>
        /// <param name="editOperations">Changes the operations the way an author edits a scaffolded migration.</param>
        public Task MigrateAsync(
            CancellationToken cancellationToken,
            Action<List<MigrationOperation>>? editOperations = null
        ) => ApplyAsync(_source, _target, editOperations, cancellationToken);

        /// <summary>
        /// Executes one statement in which <c>{0}</c> stands for the current table
        /// and <c>{1}</c> for the history table.
        /// </summary>
        /// <param name="sql">The statement to execute.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public async Task ExecuteAsync(
            string sql,
            CancellationToken cancellationToken
        )
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = string.Format(
                CultureInfo.InvariantCulture,
                sql,
                $"`{TableName}`",
                $"`{HistoryTableName}`");

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        /// <summary>Reads one expression for every history row in the order of the row changes.</summary>
        /// <param name="expression">The selected SQL expression.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public Task<IReadOnlyList<string?>> ReadHistoryAsync(
            string expression,
            CancellationToken cancellationToken
        ) => ReadAsync(
            $"SELECT CAST({expression} AS CHAR) FROM `{HistoryTableName}` ORDER BY `Id`, `Marker`;",
            cancellationToken);

        /// <summary>Reads one expression for every version of the rows in a natively versioned table.</summary>
        /// <param name="expression">The selected SQL expression.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public Task<IReadOnlyList<string?>> ReadVersionsAsync(
            string expression,
            CancellationToken cancellationToken
        ) => ReadAsync(
            $"SELECT CAST({expression} AS CHAR) FROM `{TableName}` FOR SYSTEM_TIME ALL ORDER BY `Marker`;",
            cancellationToken);

        /// <summary>Reads the events of the triggers on the current table.</summary>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public Task<IReadOnlyList<string?>> ReadTriggerEventsAsync(
            CancellationToken cancellationToken
        ) => ReadAsync(
            "SELECT CAST(EVENT_MANIPULATION AS CHAR) FROM information_schema.TRIGGERS "
            + $"WHERE TRIGGER_SCHEMA = DATABASE() AND EVENT_OBJECT_TABLE = '{TableName}' ORDER BY 1;",
            cancellationToken);

        /// <summary>Reads the name, type and nullability of every column.</summary>
        /// <param name="tableName">The table to inspect.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public Task<IReadOnlyList<string?>> ReadColumnsAsync(
            string tableName,
            CancellationToken cancellationToken
        ) => ReadAsync(
            "SELECT CONCAT(COLUMN_NAME, ' ', COLUMN_TYPE, ' ', IS_NULLABLE) FROM information_schema.COLUMNS "
            + $"WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = '{tableName}' ORDER BY COLUMN_NAME;",
            cancellationToken);

        private async Task<IReadOnlyList<string?>> ReadAsync(
            string sql,
            CancellationToken cancellationToken
        )
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = sql;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            List<string?> values = [];

            while (await reader.ReadAsync(cancellationToken))
            {
                values.Add(
                    reader.IsDBNull(0)
                        ? null
                        : reader.GetString(0));
            }

            return values;
        }

        private async Task ApplyAsync(
            TemporalMigrationContext? source,
            TemporalMigrationContext target,
            Action<List<MigrationOperation>>? editOperations,
            CancellationToken cancellationToken
        )
        {
            var targetModel = target
                .GetService<IDesignTimeModel>()
                .Model;

            var sourceModel = source
                ?.GetService<IDesignTimeModel>()
                .Model
                .GetRelationalModel();

            var operations = target
                .GetService<IMigrationsModelDiffer>()
                .GetDifferences(sourceModel, targetModel.GetRelationalModel())
                .ToList();

            editOperations?.Invoke(operations);

            var commands = target
                .GetService<IMigrationsSqlGenerator>()
                .Generate(operations, targetModel);

            foreach (var migrationCommand in commands)
            {
                await using var command = _connection.CreateCommand();
                command.CommandText = migrationCommand.CommandText;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        private static TemporalMigrationContext CreateContext(
            IntegrationDatabaseTarget target,
            string connectionString,
            string prefix,
            TableState state
        )
        {
            var builder = IntegrationTestDbContextOptions.Create<TemporalMigrationContext>();
            builder.UseMySql(connectionString, IntegrationTestEnvironment.GetServerVersion(target));
            builder.ReplaceService<IModelCacheKeyFactory, TemporalModelCacheKeyFactory>();

            return new TemporalMigrationContext(builder.Options, prefix, state);
        }
    }

    /// <summary>Describes the mapping of the table on one side of the migration.</summary>
    /// <param name="Configure">Configures the columns besides the key and the marker.</param>
    /// <param name="Name">The suffix of the current table.</param>
    /// <param name="HistoryName">The suffix of the history table.</param>
    /// <param name="PeriodStart">The period start column.</param>
    /// <param name="PeriodEnd">The period end column.</param>
    /// <param name="IsTemporal">Whether the table keeps a history.</param>
    private sealed record TableState(
        Action<EntityTypeBuilder> Configure,
        string Name = "Item",
        string HistoryName = "Item_History",
        string PeriodStart = "PeriodStart",
        string PeriodEnd = "PeriodEnd",
        bool IsTemporal = true
    );

    private sealed class TemporalMigrationContext : DbContext
    {
        private readonly string _prefix;

        public TemporalMigrationContext(
            DbContextOptions<TemporalMigrationContext> options,
            string prefix,
            TableState state
        ) : base(options)
        {
            _prefix = prefix;
            State = state;
        }

        public TableState State { get; }

        public string TableName => $"{_prefix}_{State.Name}";

        public string HistoryTableName => $"{_prefix}_{State.HistoryName}";

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => modelBuilder.Entity(
            "TemporalItem",
            entity =>
            {
                entity
                    .Property<int>("Id")
                    .ValueGeneratedNever();

                entity.HasKey("Id");
                entity.Property<int>("Marker");

                if (State.IsTemporal)
                {
                    entity.ToTable(
                        TableName,
                        table => table.IsTemporal(temporalTable =>
                        {
                            temporalTable.UseHistoryTable(HistoryTableName);
                            temporalTable.HasPeriodStart(State.PeriodStart);
                            temporalTable.HasPeriodEnd(State.PeriodEnd);
                        }));
                }
                else
                {
                    entity.ToTable(TableName);
                }

                State.Configure(entity);
            });
    }

    /// <summary>Keeps the source and target model states of one context type apart.</summary>
    [UsedImplicitly]
    private sealed class TemporalModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(
            DbContext context,
            bool designTime
        )
        {
            var migrationContext = (TemporalMigrationContext)context;

            return (migrationContext.TableName, migrationContext.State, designTime);
        }
    }
}
