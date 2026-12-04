namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>
/// Verifies connection contracts whose behavior depends on the live
/// MySqlConnector handshake and server row-count semantics.
/// </summary>
[Trait("Category", "Live")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class MySqlProviderConnectionContractTests
{
    private const string MatchedRowTable = "ProviderContractMatchedRows";
    private const string GuidItemTable = "ProviderContractGuidItems";
    private const string GuidChildTable = "ProviderContractGuidChildren";

    /// <summary>Verifies user variables retain their value on the provider's open session.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Required_user_variables_execute_session_local_arithmetic(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<DbContext>(bootstrap, requireUserVariables: true);
        await using var context = new DbContext(lease.Options);

        await context.Database.OpenConnectionAsync(CancellationToken.None);

        try
        {
            var connection = context.Database.GetDbConnection();

            // Act
            await ExecuteNonQueryAsync(connection, "SET @doka_contract_value = 41;", CancellationToken.None);

            var result = Convert.ToInt64(
                await ExecuteScalarAsync(connection, "SELECT @doka_contract_value + 1;", CancellationToken.None),
                CultureInfo.InvariantCulture);

            // Assert
            Assert.Equal(42L, result);
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    /// <summary>Verifies preparation, execution and deallocation remain on the same provider session.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    [Theory]
    [InlineData("connection-string")]
    [InlineData("db-connection")]
    [InlineData("data-source")]
    public async Task Required_user_variables_execute_a_session_local_prepared_program(
        string bootstrap
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<DbContext>(bootstrap, requireUserVariables: true);
        await using var context = new DbContext(lease.Options);

        await context.Database.OpenConnectionAsync(CancellationToken.None);

        try
        {
            var connection = context.Database.GetDbConnection();

            // Act
            // WHY: Prepared statements are session-owned; these commands form
            // one program and cannot be split across independent connections.
            await ExecuteNonQueryAsync(connection, "SET @doka_contract_sql = 'SELECT 43';", CancellationToken.None);
            await ExecuteNonQueryAsync(
                connection,
                "PREPARE doka_contract_statement FROM @doka_contract_sql;",
                CancellationToken.None);

            var result = Convert.ToInt64(
                await ExecuteScalarAsync(connection, "EXECUTE doka_contract_statement;", CancellationToken.None),
                CultureInfo.InvariantCulture);

            await ExecuteNonQueryAsync(
                connection,
                "DEALLOCATE PREPARE doka_contract_statement;",
                CancellationToken.None);

            // Assert
            Assert.Equal(43L, result);
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    private static ProviderOptionsLease<TContext> CreateOptionsLease<TContext>(
        string bootstrap,
        bool requireUserVariables
    )
        where TContext : DbContext
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<TContext>();
        var serverVersion = MySqlTestEnvironment.ServerVersion;

        void Configure(
            MySqlDbContextOptionsBuilder providerOptions
        )
        {
            if (requireUserVariables)
            {
                providerOptions.RequireUserVariables();
            }
        }

        switch (bootstrap)
        {
            case "connection-string":
                builder.UseMySql(
                    MySqlTestEnvironment.ConnectionString,
                    serverVersion,
                    Configure);

                return new ProviderOptionsLease<TContext>(builder.Options, null, null);
            case "db-connection":
                var connection = new MySqlConnection(
                    CreateBorrowedConnectionString(requireUserVariables));

                builder.UseMySql(connection, serverVersion, Configure);

                return new ProviderOptionsLease<TContext>(builder.Options, connection, null);
            case "data-source":
                var dataSource = new MySqlDataSourceBuilder(
                    CreateBorrowedConnectionString(requireUserVariables)).Build();

                builder.UseMySql(dataSource, serverVersion, Configure);

                return new ProviderOptionsLease<TContext>(builder.Options, null, dataSource);
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(bootstrap),
                    bootstrap,
                    "Unknown connection bootstrap path.");
        }
    }

    private static string CreateBorrowedConnectionString(
        bool allowUserVariables
    ) => new MySqlConnectionStringBuilder(MySqlTestEnvironment.ConnectionString)
    {
        AllowUserVariables = allowUserVariables,
        GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
        UseAffectedRows = false,
    }.ConnectionString;

    private static async Task ExecuteNonQueryAsync(
        DbConnection connection,
        string commandText,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        _ = await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<object?> ExecuteScalarAsync(
        DbConnection connection,
        string commandText,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;

        return await command.ExecuteScalarAsync(cancellationToken);
    }

    // WHY: Disposal runs database or container cleanup over asynchronous I/O; a synchronous Dispose would block on it.
    private sealed class ProviderOptionsLease<TContext> : IAsyncDisposable
        where TContext : DbContext
    {
        private readonly DbConnection? _connection;
        private readonly MySqlDataSource? _dataSource;

        public ProviderOptionsLease(
            DbContextOptions<TContext> options,
            DbConnection? connection,
            MySqlDataSource? dataSource
        )
        {
            Options = options;
            _connection = connection;
            _dataSource = dataSource;
        }

        public DbContextOptions<TContext> Options { get; }

        public async ValueTask DisposeAsync()
        {
            if (_connection is not null)
            {
                await _connection.DisposeAsync();
            }

            if (_dataSource is not null)
            {
                await _dataSource.DisposeAsync();
            }
        }
    }
}
