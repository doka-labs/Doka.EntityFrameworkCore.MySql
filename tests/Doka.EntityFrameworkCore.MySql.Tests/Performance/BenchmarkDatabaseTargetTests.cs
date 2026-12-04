namespace Doka.EntityFrameworkCore.MySql.Tests.Performance;

/// <summary>
/// Verifies benchmark targets cover the supported engine matrix and honor explicit connection overrides.
/// </summary>
public sealed class BenchmarkDatabaseTargetTests
{
    /// <summary>
    /// Verifies every supported engine line resolves to its family, version and Compose port.
    /// </summary>
    /// <param name="targetId">The engine line to resolve.</param>
    /// <param name="displayName">The expected display name.</param>
    /// <param name="isMariaDb">Whether the line is a MariaDB line.</param>
    /// <param name="serverVersion">The expected minimum server version of the line.</param>
    /// <param name="port">The port docker/compose.yml publishes for the line.</param>
    [Theory]
    [InlineData("mysql84", "MySQL 8.4", false, "8.4.0", 33068)]
    [InlineData("mysql97", "MySQL 9.7", false, "9.7.0", 33070)]
    [InlineData("mariadb1011", "MariaDB 10.11", true, "10.11.0", 33066)]
    [InlineData("mariadb114", "MariaDB 11.4", true, "11.4.0", 33067)]
    [InlineData("mariadb118", "MariaDB 11.8", true, "11.8.0", 33069)]
    [InlineData("mariadb123", "MariaDB 12.3", true, "12.3.0", 33071)]
    public void Every_supported_engine_line_resolves_to_its_family_version_and_port(
        string targetId,
        string displayName,
        bool isMariaDb,
        string serverVersion,
        int port
    )
    {
        // Act
        var target = BenchmarkDatabaseTarget.Resolve(targetId, configuredPort: null);

        // Assert
        Assert.Equal(targetId, target.TargetId);
        Assert.Equal(displayName, target.DisplayName);
        Assert.Equal(
            isMariaDb
                ? "MariaDB"
                : "MySQL",
            target.EngineFamily);

        Assert.Equal(Version.Parse(serverVersion), target.ServerVersion);
        Assert.Equal(port, target.Port);
        Assert.Equal(isMariaDb, target.IsMariaDb);
    }

    /// <summary>
    /// Verifies the benchmarks know exactly the six supported engine lines.
    /// </summary>
    [Fact]
    public void Benchmark_targets_are_exactly_the_supported_engine_lines()
    {
        // Act
        var targetIds = BenchmarkDatabaseTarget.TargetIds.Order(StringComparer.Ordinal);

        // Assert
        Assert.Equal(
            ["mariadb1011", "mariadb114", "mariadb118", "mariadb123", "mysql84", "mysql97"],
            targetIds);
    }

    /// <summary>
    /// Verifies an unknown engine line is rejected with the supported lines named.
    /// </summary>
    [Fact]
    public void Unknown_engine_line_is_rejected()
    {
        // Arrange
        void Act() => BenchmarkDatabaseTarget.Resolve("mysql80", configuredPort: null);

        // Act
        var recordedException = Record.Exception(Act);

        // Assert
        var exception = Assert.IsType<InvalidOperationException>(recordedException);
        Assert.Contains("mysql84", exception.Message);
    }

    /// <summary>
    /// Verifies explicit port overrides the default of the engine line.
    /// </summary>
    [Fact]
    public void Explicit_port_overrides_the_default_of_the_engine_line()
    {
        // Act
        var target = BenchmarkDatabaseTarget.Resolve("mysql84", "49152");

        // Assert
        Assert.Equal(49152, target.Port);
    }

    /// <summary>
    /// Verifies invalid explicit port is rejected.
    /// </summary>
    /// <param name="configuredPort">The malformed or out-of-range port override.</param>
    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("not-a-port")]
    public void Invalid_explicit_port_is_rejected(
        string configuredPort
    )
    {
        // Arrange
        void Act() => BenchmarkDatabaseTarget.Resolve("mysql84", configuredPort);

        // Act
        var recordedException = Record.Exception(Act);

        // Assert
        var exception = Assert.IsType<InvalidOperationException>(recordedException);
        Assert.Contains("TCP port between 1 and 65535", exception.Message);
    }
}
