namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>
/// Enforces the repository rule that protects the users of the Compose file.
/// </summary>
public sealed class RepositoryConformanceTests
{
    /// <summary>Verifies that no database port of the Compose file is reachable from another host.</summary>
    [Fact]
    public void Compose_database_ports_bind_only_to_loopback()
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();

        // Act
        var published = File
            .ReadLines(Path.Combine(repositoryRoot, "docker", "compose.yml"))
            .Select(static line => line.Trim())
            .Where(static line => line.EndsWith(":3306\"", StringComparison.Ordinal))
            .ToArray();

        // Assert
        Assert.NotEmpty(published);
        Assert.All(published, static line => Assert.StartsWith("- \"127.0.0.1:", line, StringComparison.Ordinal));
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Doka.EntityFrameworkCore.MySql.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate the Doka.EntityFrameworkCore.MySql repository root.");
    }
}
