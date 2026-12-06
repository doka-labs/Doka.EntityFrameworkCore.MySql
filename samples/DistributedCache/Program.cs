const string databaseName = "doka_example_distributed_cache";
const string tableName = "DistributedCache";

var database = ExampleDatabaseConfiguration.Create(databaseName);
var cancellationToken = CancellationToken.None;

// WHY: The cache never creates database objects; a deployment runs the script of the schema first. The
// server connection selects no database because the sample creates its own.
var serverConnectionString = new MySqlConnectionStringBuilder(database.ConnectionString)
{
    Database = string.Empty,
}.ConnectionString;

await using var connection = new MySqlConnection(serverConnectionString);
await connection.OpenAsync(cancellationToken);
await ExecuteAsync(connection, $"DROP DATABASE IF EXISTS `{databaseName}`", cancellationToken);
await ExecuteAsync(connection, $"CREATE DATABASE `{databaseName}`", cancellationToken);
await ExecuteAsync(connection, MySqlCacheSchema.GetCreateScript(databaseName, tableName), cancellationToken);

var services = new ServiceCollection();
services.AddDistributedMySqlCache(options =>
{
    options.ConnectionString = database.ConnectionString;
    options.SchemaName = databaseName;
    options.TableName = tableName;
});

await using var provider = services.BuildServiceProvider();
var cache = provider.GetRequiredService<IDistributedCache>();

await cache.SetAsync(
    "greeting",
    "Hello from the cache"u8.ToArray(),
    new DistributedCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
    },
    cancellationToken);

var cached = await cache.GetAsync("greeting", cancellationToken)
    ?? throw new InvalidOperationException("The cache did not return the entry it just stored.");

Console.WriteLine($"Read back: {Encoding.UTF8.GetString(cached)}");

await cache.RemoveAsync("greeting", cancellationToken);
if (await cache.GetAsync("greeting", cancellationToken) is not null)
{
    throw new InvalidOperationException("The cache still returned an entry after its removal.");
}

await ExecuteAsync(connection, $"DROP DATABASE `{databaseName}`", cancellationToken);
Console.WriteLine("Distributed cache example completed successfully.");

static async Task ExecuteAsync(
    MySqlConnection connection,
    string commandText,
    CancellationToken cancellationToken
)
{
    await using var command = connection.CreateCommand();
    command.CommandText = commandText;
    await command.ExecuteNonQueryAsync(cancellationToken);
}
