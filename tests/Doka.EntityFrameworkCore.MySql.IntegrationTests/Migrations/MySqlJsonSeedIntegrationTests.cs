using System.Text.Json.Nodes;

namespace Doka.EntityFrameworkCore.MySql.IntegrationTests;

/// <summary>
/// Executes provider-generated native JSON seed operations and verifies their
/// materialization against every supported server.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "MigrationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed class MySqlJsonSeedIntegrationTests
{
    /// <summary>
    /// Verifies my sql84 executes native JSON seeds.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MySql84 })]
    [InlineData(MySqlGuidFormat.Binary16)]
    [InlineData(MySqlGuidFormat.Char36)]
    public Task MySql84_executes_native_json_seeds(
        MySqlGuidFormat guidFormat
    ) => VerifyNativeJsonSeedsAsync(IntegrationDatabaseTarget.MySql84, guidFormat, CancellationToken.None);

    /// <summary>
    /// Verifies my sql97 executes native JSON seeds.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MySql97 })]
    [InlineData(MySqlGuidFormat.Binary16)]
    [InlineData(MySqlGuidFormat.Char36)]
    public Task MySql97_executes_native_json_seeds(
        MySqlGuidFormat guidFormat
    ) => VerifyNativeJsonSeedsAsync(IntegrationDatabaseTarget.MySql97, guidFormat, CancellationToken.None);

    /// <summary>
    /// Verifies maria db1011 executes native JSON seeds.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb1011 })]
    [InlineData(MySqlGuidFormat.Binary16)]
    [InlineData(MySqlGuidFormat.Char36)]
    public Task MariaDb1011_executes_native_json_seeds(
        MySqlGuidFormat guidFormat
    ) => VerifyNativeJsonSeedsAsync(IntegrationDatabaseTarget.MariaDb1011, guidFormat, CancellationToken.None);

    /// <summary>
    /// Verifies maria db114 executes native JSON seeds.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb114 })]
    [InlineData(MySqlGuidFormat.Binary16)]
    [InlineData(MySqlGuidFormat.Char36)]
    public Task MariaDb114_executes_native_json_seeds(
        MySqlGuidFormat guidFormat
    ) => VerifyNativeJsonSeedsAsync(IntegrationDatabaseTarget.MariaDb114, guidFormat, CancellationToken.None);

    /// <summary>
    /// Verifies maria db118 executes native JSON seeds.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb118 })]
    [InlineData(MySqlGuidFormat.Binary16)]
    [InlineData(MySqlGuidFormat.Char36)]
    public Task MariaDb118_executes_native_json_seeds(
        MySqlGuidFormat guidFormat
    ) => VerifyNativeJsonSeedsAsync(IntegrationDatabaseTarget.MariaDb118, guidFormat, CancellationToken.None);

    /// <summary>
    /// Verifies maria db123 executes native JSON seeds.
    /// </summary>
    [RequiresDatabaseTargetsTheory(new[] { IntegrationDatabaseTarget.MariaDb123 })]
    [InlineData(MySqlGuidFormat.Binary16)]
    [InlineData(MySqlGuidFormat.Char36)]
    public Task MariaDb123_executes_native_json_seeds(
        MySqlGuidFormat guidFormat
    ) => VerifyNativeJsonSeedsAsync(IntegrationDatabaseTarget.MariaDb123, guidFormat, CancellationToken.None);

    /// <summary>
    /// Verifies native json seeds for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="target">The database target used by the test.</param>
    /// <param name="guidFormat">The guid format.</param>
    private static async Task VerifyNativeJsonSeedsAsync(
        IntegrationDatabaseTarget target,
        MySqlGuidFormat guidFormat,
        CancellationToken cancellationToken
    )
    {
        var connectionString = new MySqlConnectionStringBuilder(
            IntegrationTestEnvironment.GetConnectionString(target))
        {
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
            Pooling = false,
        }.ConnectionString;

        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);

        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await CleanupAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await VerifyNativeJsonSeedsAsync(connection, serverVersion, guidFormat, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            await CleanupAsync(connection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Verifies native json seeds for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    /// <param name="serverVersion">The configured database server version.</param>
    /// <param name="guidFormat">The guid format.</param>
    private static async Task VerifyNativeJsonSeedsAsync(
        MySqlConnection connection,
        MySqlServerVersion serverVersion,
        MySqlGuidFormat guidFormat,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new JsonSeedIntegrationContext(
            IntegrationTestDbContextOptions
                .Create<JsonSeedIntegrationContext>()
                .UseMySql(
                    connection,
                    serverVersion,
                    options => options.DefaultGuidFormat(guidFormat))
                .Options);

        // Act
        var model = context.GetService<IDesignTimeModel>()
            .Model;

        var operations = context
            .GetService<IMigrationsModelDiffer>()
            .GetDifferences(null, model.GetRelationalModel());

        var generator = context.GetService<IMigrationsSqlGenerator>();
        var relationalConnection = context.GetService<IRelationalConnection>();

        foreach (var command in generator.Generate(operations, model))
        {
            _ = await command
                .ExecuteNonQueryAsync(relationalConnection, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }

        context.ChangeTracker.Clear();
        var record = await context
            .Set<JsonSeedIntegrationRecord>()
            .SingleAsync(entity => entity.Id == 1, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        var createTable = Assert.Single(operations.OfType<CreateTableOperation>());
        var columns = createTable.Columns.ToDictionary(column => column.Name, StringComparer.Ordinal);

        Assert.Equal(typeof(JsonElement), columns[nameof(JsonSeedIntegrationRecord.Element)].ClrType);
        Assert.Equal(typeof(JsonDocument), columns[nameof(JsonSeedIntegrationRecord.Document)].ClrType);
        Assert.Equal(typeof(JsonNode), columns[nameof(JsonSeedIntegrationRecord.Node)].ClrType);
        Assert.Equal(typeof(JsonObject), columns[nameof(JsonSeedIntegrationRecord.ObjectValue)].ClrType);
        Assert.Equal(typeof(JsonArray), columns[nameof(JsonSeedIntegrationRecord.Array)].ClrType);

        var insert = Assert.Single(operations.OfType<InsertDataOperation>());

        Assert.All(
            insert
                .Columns
                .Select((column, index) => (column, index))
                .Where(item => item.column != nameof(JsonSeedIntegrationRecord.Id)),
            item => Assert.IsType<string>(insert.Values[0, item.index]));

        AssertJsonEqual(JsonSeedIntegrationContract.ElementJson, record.Element.GetRawText());
        AssertJsonEqual(JsonSeedIntegrationContract.DocumentJson, record.Document.RootElement.GetRawText());
        AssertJsonEqual(JsonSeedIntegrationContract.NodeJson, record.Node.ToJsonString());
        AssertJsonEqual(JsonSeedIntegrationContract.ObjectJson, record.ObjectValue.ToJsonString());
        AssertJsonEqual(JsonSeedIntegrationContract.ArrayJson, record.Array.ToJsonString());
    }

    private static void AssertJsonEqual(
        string expected,
        string actual
    )
    {
        var expectedNode = JsonNode.Parse(expected);

        var actualNode = JsonNode.Parse(actual);

        Assert.True(JsonNode.DeepEquals(expectedNode, actualNode));
    }

    /// <summary>
    /// Removes the test objects while observing the supplied token.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    private static async Task CleanupAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP TABLE IF EXISTS `{JsonSeedIntegrationContract.Table}`;";
        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
