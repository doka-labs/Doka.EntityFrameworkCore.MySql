namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>
/// Enforces the repository rules that protect the users of the public documentation and of the Compose file.
/// </summary>
public sealed partial class RepositoryConformanceTests
{
    private static readonly HashSet<string> s_queryTypes =
    [
        with(StringComparer.Ordinal),
        "MySqlDbFunctionsExtensions", "MySqlNetTopologySuiteDbFunctionsExtensions",
    ];

    private static readonly HashSet<string> s_configurationTypes =
    [
        with(StringComparer.Ordinal),

        "MySqlDbContextOptionsBuilderExtensions",
        "MySqlEntityTypeBuilderExtensions",
        "MySqlIndexBuilderExtensions",
        "MySqlModelBuilderExtensions",
        "MySqlNetTopologySuiteDbContextOptionsBuilderExtensions",
        "MySqlNetTopologySuiteIndexBuilderExtensions",
        "MySqlNetTopologySuitePropertyBuilderExtensions",
        "MySqlNetTopologySuiteServiceCollectionExtensions",
        "MySqlPropertyBuilderExtensions",
        "MySqlServiceCollectionExtensions",
        "MySqlDbContextOptionsBuilder",
        "MySqlReverseEngineeringOptionsBuilder",
    ];

    /// <summary>Verifies that every public query and configuration method is named in its guide.</summary>
    /// <param name="guide">The guide that documents the methods.</param>
    /// <param name="queryMethods">Whether the guide documents the query functions instead of the configuration.</param>
    [Theory]
    [InlineData("docs/guides/query-functions.md", true)]
    [InlineData("docs/guides/provider-configuration.md", false)]
    public void Public_api_methods_are_named_in_their_guide(
        string guide,
        bool queryMethods
    )
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();
        var documented = DocumentedMethodPattern()
            .Matches(File.ReadAllText(Path.Combine(repositoryRoot, guide)))
            .Select(static match => match.Groups["method"].Value)
            .ToHashSet(StringComparer.Ordinal);

        // Act
        var missing = PublicMethods(repositoryRoot, queryMethods)
            .Where(method => !documented.Contains(method))
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.Empty(missing);
    }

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

    private static HashSet<string> PublicMethods(
        string repositoryRoot,
        bool queryMethods
    )
    {
        var methods = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relativePath in new[]
            {
                "src/Doka.EntityFrameworkCore.MySql/PublicAPI.Unshipped.txt",
                "src/Doka.EntityFrameworkCore.MySql.NetTopologySuite/PublicAPI.Unshipped.txt",
            })
        {
            foreach (var line in File.ReadLines(Path.Combine(repositoryRoot, relativePath)))
            {
                var match = PublicMethodPattern()
                    .Match(line);

                // WHY: A member named like its type is a constructor, which the guides do not list.
                if (!match.Success
                    || match.Groups["type"].Value == match.Groups["method"].Value)
                {
                    continue;
                }

                var type = match.Groups["type"].Value;
                var isConfiguration = s_configurationTypes.Contains(type)
                    || (type == "MySqlServerVersion"
                        && line.StartsWith("static ", StringComparison.Ordinal));

                if (queryMethods
                        ? s_queryTypes.Contains(type)
                        : isConfiguration)
                {
                    methods.Add(match.Groups["method"].Value);
                }
            }
        }

        return methods;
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

    [GeneratedRegex(
        "^(?:override |static )?Doka\\.EntityFrameworkCore\\.MySql\\."
        + "(?<type>MySql[A-Za-z0-9]+)\\.(?<method>[A-Za-z][A-Za-z0-9]*)"
        + "(?:<[^>]+>)?\\(",
        RegexOptions.CultureInvariant)]
    private static partial Regex PublicMethodPattern();

    [GeneratedRegex(
        "`(?:[A-Za-z][A-Za-z0-9]*\\.)?(?<method>[A-Za-z][A-Za-z0-9]*)"
        + "(?:<[^>]+>)?\\s*\\(",
        RegexOptions.CultureInvariant)]
    private static partial Regex DocumentedMethodPattern();
}
