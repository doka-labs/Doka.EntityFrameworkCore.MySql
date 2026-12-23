namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>Contains the isolated schema and the two model states of one rename.</summary>
public sealed partial class MySqlMigrationDependentRenameTests
{
    private static TheoryData<string> SelectTargets(
        Func<IntegrationDatabaseTarget, bool> predicate
    )
    {
        var targets = new TheoryData<string>();

        foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
        {
            if (target != IntegrationDatabaseTarget.MySql80
                && predicate(target))
            {
                targets.Add(target.ToString());
            }
        }

        return targets;
    }

    /// <summary>Owns one table that exists in the source model state and removes it on disposal.</summary>
    private sealed class RenameSchema : IAsyncDisposable
    {
        private readonly MySqlConnection _connection;
        private readonly RenameContext _source;
        private readonly string _tableName;
        private readonly RenameContext _target;
        private readonly bool _throughHandler;

        private RenameSchema(
            MySqlConnection connection,
            RenameContext source,
            RenameContext target,
            string tableName,
            bool throughHandler
        )
        {
            _connection = connection;
            _source = source;
            _target = target;
            _tableName = tableName;
            _throughHandler = throughHandler;
        }

        public string HistoryTableName => _tableName + "_History";

        public async ValueTask DisposeAsync()
        {
            if (_connection.State == ConnectionState.Open)
            {
                await using var command = _connection.CreateCommand();
                command.CommandText = $"DROP TABLE IF EXISTS `{_tableName}`, `{HistoryTableName}`;";
                await command.ExecuteNonQueryAsync(CancellationToken.None);
            }

            await _source.DisposeAsync();
            await _target.DisposeAsync();
            await _connection.DisposeAsync();
        }

        /// <summary>Creates the table from the source model state.</summary>
        /// <param name="targetName">The selected database target.</param>
        /// <param name="configureSource">Configures the columns before the rename.</param>
        /// <param name="configureTarget">Configures the columns after the rename.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        /// <param name="temporal">Whether both model states map a system-versioned table.</param>
        /// <param name="throughHandler">Whether a custom handler renders every operation of the migration.</param>
        public static async Task<RenameSchema> CreateAsync(
            string targetName,
            Action<EntityTypeBuilder> configureSource,
            Action<EntityTypeBuilder> configureTarget,
            CancellationToken cancellationToken,
            bool temporal = false,
            bool throughHandler = false
        )
        {
            var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
            var connectionString = IntegrationTestEnvironment.GetConnectionString(target);
            var tableName = $"dependent_rename_{Guid.NewGuid():N}";
            var connection = new MySqlConnection(connectionString);
            var schema = new RenameSchema(
                connection,
                CreateContext(target, connectionString, tableName, configureSource, temporal, throughHandler),
                CreateContext(target, connectionString, tableName, configureTarget, temporal, throughHandler),
                tableName,
                throughHandler);

            try
            {
                await connection.OpenAsync(cancellationToken);
                await schema.ApplyAsync(source: null, schema._source, cancellationToken);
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
        public Task MigrateAsync(
            CancellationToken cancellationToken
        ) => ApplyAsync(_source, _target, cancellationToken);

        /// <summary>Executes one statement in which <c>{0}</c> stands for the table.</summary>
        /// <param name="sql">The statement to execute.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public async Task ExecuteAsync(
            string sql,
            CancellationToken cancellationToken
        )
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = string.Format(CultureInfo.InvariantCulture, sql, $"`{_tableName}`");
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        /// <summary>Reads one expression for every row in key order.</summary>
        /// <param name="expression">The selected SQL expression.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        /// <param name="tableName">The table to read, or <see langword="null" /> for the renamed table.</param>
        public async Task<IReadOnlyList<string?>> ReadAsync(
            string expression,
            CancellationToken cancellationToken,
            string? tableName = null
        )
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = $"SELECT CAST({expression} AS CHAR) FROM `{tableName ?? _tableName}` ORDER BY `Id`;";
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

        /// <summary>Reads the generation attributes the server reports for one column.</summary>
        /// <param name="columnName">The column to inspect.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public Task<string?> ReadColumnExtraAsync(
            string columnName,
            CancellationToken cancellationToken
        ) => ReadColumnMetadataAsync("EXTRA", columnName, cancellationToken);

        /// <summary>Reads the comment of one column.</summary>
        /// <param name="columnName">The column to inspect.</param>
        /// <param name="cancellationToken">The token observed during database work.</param>
        public Task<string?> ReadColumnCommentAsync(
            string columnName,
            CancellationToken cancellationToken
        ) => ReadColumnMetadataAsync("COLUMN_COMMENT", columnName, cancellationToken);

        private async Task<string?> ReadColumnMetadataAsync(
            string metadata,
            string columnName,
            CancellationToken cancellationToken
        )
        {
            await using var command = _connection.CreateCommand();
            command.CommandText = $"SELECT {metadata} FROM information_schema.COLUMNS "
                + "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND COLUMN_NAME = @column;";

            command.Parameters.AddWithValue("@table", _tableName);
            command.Parameters.AddWithValue("@column", columnName);

            return await command.ExecuteScalarAsync(cancellationToken) as string;
        }

        private async Task ApplyAsync(
            RenameContext? source,
            RenameContext target,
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
                .GetDifferences(sourceModel, targetModel.GetRelationalModel());

            if (_throughHandler)
            {
                operations = operations
                    .Select(static operation => new HandledOperation(operation))
                    .ToArray();
            }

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

        private static RenameContext CreateContext(
            IntegrationDatabaseTarget target,
            string connectionString,
            string tableName,
            Action<EntityTypeBuilder> configure,
            bool temporal,
            bool throughHandler
        )
        {
            var builder = IntegrationTestDbContextOptions.Create<RenameContext>();
            builder.UseMySql(connectionString, IntegrationTestEnvironment.GetServerVersion(target));
            builder.ReplaceService<IModelCacheKeyFactory, RenameModelCacheKeyFactory>();

            if (throughHandler)
            {
                ((IDbContextOptionsBuilderInfrastructure)builder).AddOrUpdateExtension(new HandlerOptionsExtension());
            }

            return new RenameContext(builder.Options, tableName, configure, temporal);
        }
    }

    private sealed class RenameContext : DbContext
    {
        private readonly Action<EntityTypeBuilder> _configure;
        private readonly string _tableName;
        private readonly bool _temporal;

        public RenameContext(
            DbContextOptions<RenameContext> options,
            string tableName,
            Action<EntityTypeBuilder> configure,
            bool temporal
        ) : base(options)
        {
            _tableName = tableName;
            _configure = configure;
            _temporal = temporal;
        }

        /// <summary>Gets the values that distinguish one configured model from another.</summary>
        public (string TableName, Action<EntityTypeBuilder> Configure) ModelIdentity => (_tableName, _configure);

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => modelBuilder.Entity(
            "RenameItem",
            entity =>
            {
                entity.Property<int>("Id");
                entity.HasKey("Id");

                if (_temporal)
                {
                    entity.ToTable(
                        _tableName,
                        table => table.IsTemporal(temporalTable
                            => temporalTable.UseHistoryTable(_tableName + "_History")));
                }
                else
                {
                    entity.ToTable(_tableName);
                }

                _configure(entity);
            });
    }

    /// <summary>Keeps the source and target model states of one context type apart.</summary>
    [UsedImplicitly]
    private sealed class RenameModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(
            DbContext context,
            bool designTime
        ) => (((RenameContext)context).ModelIdentity, designTime);
    }
}
