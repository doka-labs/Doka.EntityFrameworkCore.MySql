namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Executes provider-generated text literals under the SQL modes whose string
/// parsing rules differ across supported MySQL and MariaDB engines.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "ConfigurationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed partial class MySqlSqlModeContractTests
{
    private static readonly string[] s_sqlModes =
    [
        string.Empty,
        "NO_BACKSLASH_ESCAPES",
        "ANSI_QUOTES",
        "ANSI_QUOTES,NO_BACKSLASH_ESCAPES,STRICT_TRANS_TABLES",
    ];

    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Returns every selected supported engine crossed with every configured SQL mode.</summary>
    public static IEnumerable<TheoryDataRow<string, string>> SqlModeCases => SelectedSupportedTargets.SelectMany(target
        => s_sqlModes.Select(sqlMode => new TheoryDataRow<string, string>(target.Data, sqlMode)));

    /// <summary>Verifies a generated text literal stores its exact bytes in the SQL mode.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SqlModeCases))]
    public Task Text_literal_preserves_its_bytes_in_the_sql_mode(
        string targetName,
        string sqlMode
    ) => WithSqlModeSessionAsync(targetName, sqlMode, VerifyTextLiteralAsync, CancellationToken.None);

    /// <summary>Verifies an escaped JSON path literal selects its member in the SQL mode.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SqlModeCases))]
    public Task Json_path_literal_selects_its_member_in_the_sql_mode(
        string targetName,
        string sqlMode
    ) => WithSqlModeSessionAsync(
        targetName,
        sqlMode,
        (session, cancellationToken) => VerifyJsonPathLiteralContractAsync(
            session.Connection,
            session.Context,
            cancellationToken),
        CancellationToken.None);

    /// <summary>Verifies migration literals keep their text and leave the SQL mode unchanged.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SqlModeCases))]
    public Task Migration_literals_preserve_their_text_and_the_sql_mode(
        string targetName,
        string sqlMode
    ) => WithSqlModeSessionAsync(
        targetName,
        sqlMode,
        (session, cancellationToken) => VerifyMigrationLiteralContractAsync(
            session.Connection,
            session.Context,
            session.SqlMode,
            cancellationToken),
        CancellationToken.None);

    /// <summary>Verifies a failed migration restores the caller's session in the SQL mode.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SqlModeCases))]
    public Task Failed_migration_restores_the_caller_session_in_the_sql_mode(
        string targetName,
        string sqlMode
    ) => WithSqlModeSessionAsync(
        targetName,
        sqlMode,
        (session, cancellationToken) => VerifyFailedMigrationRestoresSessionAsync(
            session.Connection,
            session.Context,
            session.SqlMode,
            cancellationToken),
        CancellationToken.None);

    /// <summary>Verifies the synchronous migration path restores the session after a failure.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Synchronous_failed_migration_restores_the_caller_session(
        string targetName
    ) => WithSqlModeSessionAsync(
        targetName,
        sqlMode: null,
        (session, cancellationToken) =>
        {
            // WHY: This scenario qualifies the synchronous command path; the token only guards entry.
            cancellationToken.ThrowIfCancellationRequested();
            VerifySynchronousFailedMigrationSessionRestoration(session.Connection, session.Context);

            return Task.CompletedTask;
        },
        CancellationToken.None);

    /// <summary>Verifies a canceled migration restores the caller's session.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Canceled_migration_restores_the_caller_session(
        string targetName
    ) => WithSqlModeSessionAsync(
        targetName,
        sqlMode: null,
        (session, cancellationToken) => VerifyCanceledMigrationRestoresSessionAsync(
            session.ConnectionString,
            session.Connection,
            session.Context,
            cancellationToken),
        CancellationToken.None);

    /// <summary>Verifies a pooled connection is reusable after a failed migration.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Pooled_connection_is_reusable_after_a_failed_migration(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        return VerifyPoolReuseAfterFailureAsync(
            CreateSqlModeConnectionString(target),
            GetContractServerVersion(target),
            CancellationToken.None);
    }

    /// <summary>Verifies a failed session cleanup evicts the caller's connection from the pool.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Failed_session_cleanup_evicts_the_caller_connection(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        return VerifyCleanupFailureEvictsCallerConnectionAsync(
            CreateSqlModeConnectionString(target),
            GetContractServerVersion(target),
            CancellationToken.None);
    }

    /// <summary>Verifies the synchronous path evicts the connection after a failed session cleanup.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public void Synchronous_failed_session_cleanup_evicts_the_caller_connection(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        VerifySynchronousCleanupFailurePoolEviction(
            CreateSqlModeConnectionString(target),
            GetContractServerVersion(target));
    }

    private static MySqlServerVersion GetContractServerVersion(
        IntegrationDatabaseTarget target
    ) => target switch
    {
        IntegrationDatabaseTarget.MySql84 => MySqlServerVersion.MySql(new Version(8, 4, 0)),
        IntegrationDatabaseTarget.MySql97 => MySqlServerVersion.MySql(new Version(9, 7, 0)),
        IntegrationDatabaseTarget.MariaDb1011 => MySqlServerVersion.MariaDb(new Version(10, 11, 0)),
        IntegrationDatabaseTarget.MariaDb114 => MySqlServerVersion.MariaDb(new Version(11, 4, 0)),
        IntegrationDatabaseTarget.MariaDb118 => MySqlServerVersion.MariaDb(new Version(11, 8, 0)),
        IntegrationDatabaseTarget.MariaDb123 => MySqlServerVersion.MariaDb(new Version(12, 3, 0)),
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null),
    };

    private static string CreateSqlModeConnectionString(
        IntegrationDatabaseTarget target
    ) => new MySqlConnectionStringBuilder(IntegrationTestEnvironment.GetConnectionString(target))
    {
        GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
        Pooling = false,
    }.ConnectionString;

    private static async Task WithSqlModeSessionAsync(
        string targetName,
        string? sqlMode,
        Func<SqlModeSession, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
        var connectionString = CreateSqlModeConnectionString(target);

        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var context = new SqlModeContractContext(
            IntegrationTestDbContextOptions
                .Create<SqlModeContractContext>()
                .UseMySql(connection, GetContractServerVersion(target))
                .Options);

        if (sqlMode is not null)
        {
            await SetSqlModeAsync(connection, sqlMode, cancellationToken)
                .ConfigureAwait(false);
        }

        // WHY: The server normalizes a mode list, so the session reports the mode the scenario must find again.
        var effectiveSqlMode = await ReadSqlModeAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        await scenario(
                new SqlModeSession(
                    connection,
                    context,
                    connectionString,
                    effectiveSqlMode),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task SetSqlModeAsync(
        MySqlConnection connection,
        string sqlMode,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SET SESSION sql_mode = @sqlMode";
        command.Parameters.AddWithValue("@sqlMode", sqlMode);

        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<string> ReadSqlModeAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT @@SESSION.sql_mode;";

        return Assert.IsType<string>(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false));
    }

    private sealed record SqlModeSession(
        MySqlConnection Connection,
        SqlModeContractContext Context,
        string ConnectionString,
        string SqlMode
    );

    private sealed class SqlModeContractContext : DbContext
    {
        public SqlModeContractContext(
            DbContextOptions<SqlModeContractContext> options
        ) : base(options) { }
    }
}
