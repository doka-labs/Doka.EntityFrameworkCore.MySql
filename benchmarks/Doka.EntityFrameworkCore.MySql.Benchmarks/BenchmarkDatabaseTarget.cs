namespace Doka.EntityFrameworkCore.MySql.Benchmarks;

internal sealed class BenchmarkDatabaseTarget
{
    private const string BenchmarkTargetVariable = "DOKA_BENCHMARK_TARGET";
    private const string BenchmarkPortVariable = "DOKA_BENCHMARK_DATABASE_PORT";
    private const string MySql84TargetId = "mysql84";

    // WHY: The default ports are the ones docker/compose.yml publishes for each service.
    private static readonly Dictionary<string, (string DisplayName, bool IsMariaDb, Version ServerVersion, int Port)>
        s_targets = new(StringComparer.Ordinal)
        {
            ["mysql84"] = ("MySQL 8.4", false, new Version(8, 4, 0), 33068),
            ["mysql97"] = ("MySQL 9.7", false, new Version(9, 7, 0), 33070),
            ["mariadb1011"] = ("MariaDB 10.11", true, new Version(10, 11, 0), 33066),
            ["mariadb114"] = ("MariaDB 11.4", true, new Version(11, 4, 0), 33067),
            ["mariadb118"] = ("MariaDB 11.8", true, new Version(11, 8, 0), 33069),
            ["mariadb123"] = ("MariaDB 12.3", true, new Version(12, 3, 0), 33071),
        };

    private BenchmarkDatabaseTarget(
        string targetId,
        string displayName,
        string engineFamily,
        Version serverVersion,
        string host,
        int port,
        bool isMariaDb
    )
    {
        TargetId = targetId;
        DisplayName = displayName;
        EngineFamily = engineFamily;
        ServerVersion = serverVersion;
        Host = host;
        Port = port;
        IsMariaDb = isMariaDb;
    }

    public static BenchmarkDatabaseTarget Current { get; } = ResolveFromEnvironment();

    public string TargetId { get; }

    public string DisplayName { get; }

    public string EngineFamily { get; }

    public Version ServerVersion { get; }

    public string Host { get; }

    public int Port { get; }

    public bool IsMariaDb { get; }

    /// <summary>Gets the identifiers of every engine line the benchmarks can run against.</summary>
    internal static IReadOnlyCollection<string> TargetIds => s_targets.Keys;

    public string CreateConnectionString(
        string databaseName
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        var builder = new MySqlConnectionStringBuilder
        {
            Server = Host,
            Port = (uint)Port,
            Database = databaseName,
            UserID = "root",
            Password = "root_password",
        };

        return builder.ConnectionString;
    }

    public MySqlServerVersion CreateServerVersion() => IsMariaDb
        ? MySqlServerVersion.MariaDb(ServerVersion)
        : MySqlServerVersion.MySql(ServerVersion);

    private static BenchmarkDatabaseTarget ResolveFromEnvironment()
    {
        var configuredTarget = Environment.GetEnvironmentVariable(BenchmarkTargetVariable);
        var configuredPort = Environment.GetEnvironmentVariable(BenchmarkPortVariable);
        return Resolve(configuredTarget, configuredPort);
    }

    internal static BenchmarkDatabaseTarget Resolve(
        string? configuredTarget,
        string? configuredPort
    )
    {
        var targetId = string.IsNullOrWhiteSpace(configuredTarget)
            ? MySql84TargetId
            : configuredTarget.ToLowerInvariant();

        if (!s_targets.TryGetValue(targetId, out var target))
        {
            throw new InvalidOperationException(
                $"Unsupported benchmark target '{configuredTarget}'. "
                + $"Set {BenchmarkTargetVariable} to one of: "
                + $"{string.Join(", ", s_targets.Keys.Order(StringComparer.Ordinal))}.");
        }

        return new BenchmarkDatabaseTarget(
            targetId,
            target.DisplayName,
            target.IsMariaDb
                ? "MariaDB"
                : "MySQL",
            target.ServerVersion,
            host: "127.0.0.1",
            port: ResolvePort(configuredPort, target.Port),
            isMariaDb: target.IsMariaDb);
    }

    private static int ResolvePort(
        string? configuredPort,
        int defaultPort
    )
    {
        if (string.IsNullOrWhiteSpace(configuredPort))
        {
            return defaultPort;
        }

        if (int.TryParse(configuredPort, out var port)
            && port is > 0 and <= 65535)
        {
            return port;
        }

        throw new InvalidOperationException($"{BenchmarkPortVariable} must be a TCP port between 1 and 65535.");
    }
}
