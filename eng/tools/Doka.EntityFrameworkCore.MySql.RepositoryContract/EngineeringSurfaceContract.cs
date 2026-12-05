using System.Xml.Linq;

namespace Doka.EntityFrameworkCore.MySql.RepositoryContract;

/// <summary>Checks the product-specific rules of the scripts, the Compose file and the project graph.</summary>
internal static partial class EngineeringSurfaceContract
{
    public static IReadOnlyList<string> Validate(
        string repositoryRoot
    )
    {
        List<string> errors = [];
        ValidateShellPortability(repositoryRoot, errors);
        ValidateComposeBoundary(repositoryRoot, errors);
        ValidateDependencyBoundary(repositoryRoot, errors);
        ValidateTestRunnerBoundary(repositoryRoot, errors);
        ValidateReferencedScripts(repositoryRoot, errors);
        return errors;
    }

    private static void ValidateShellPortability(
        string root,
        List<string> errors
    )
    {
        foreach (var script in Directory.EnumerateFiles(Path.Combine(root, "eng"), "*.sh", SearchOption.AllDirectories))
        {
            var executable = File
                .ReadLines(script)
                .Where(static line => !line
                    .TrimStart()
                    .StartsWith('#'))
                .ToArray();

            if (executable.Any(line => line.Contains("mapfile", StringComparison.Ordinal)
                    || line.Contains("readarray", StringComparison.Ordinal)
                    || line.Contains("declare -A", StringComparison.Ordinal))
                || executable.Any(line => BashCaseConversion()
                    .IsMatch(line)))
            {
                errors.Add($"{Relative(root, script)}: Shell must remain compatible with Bash 3.2.");
            }
        }
    }

    private static void ValidateComposeBoundary(
        string root,
        List<string> errors
    )
    {
        var published = File
            .ReadLines(Path.Combine(root, "docker", "compose.yml"))
            .Select(static line => line.Trim())
            .Where(static line => line.StartsWith("- \"", StringComparison.Ordinal)
                && line.EndsWith(":3306\"", StringComparison.Ordinal))
            .Select(static line => line[3..^1])
            .ToHashSet(StringComparer.Ordinal);

        var expected = new HashSet<string>(StringComparer.Ordinal)
        {
            "127.0.0.1:${DOKA_MYSQL84_PORT:-33068}:3306",
            "127.0.0.1:${DOKA_MYSQL97_PORT:-33070}:3306",
            "127.0.0.1:${DOKA_MARIADB1011_PORT:-33066}:3306",
            "127.0.0.1:${DOKA_MARIADB114_PORT:-33067}:3306",
            "127.0.0.1:${DOKA_MARIADB118_PORT:-33069}:3306",
            "127.0.0.1:${DOKA_MARIADB123_PORT:-33071}:3306",
        };

        if (!published.SetEquals(expected))
        {
            errors.Add("docker/compose.yml: database ports must bind only to IPv4 loopback.");
        }
    }

    private static void ValidateDependencyBoundary(
        string root,
        List<string> errors
    )
    {
        const string specification = "Microsoft.EntityFrameworkCore.Relational.Specification.Tests";
        const string runner = "xunit.runner.visualstudio";
        List<string> consumers = [];
        foreach (var project in Directory
            .EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path
                .Split(Path.DirectorySeparatorChar)
                .Contains("artifacts", StringComparer.Ordinal)))
        {
            var document = XDocument.Load(project);
            var references = document
                .Descendants("PackageReference")
                .ToArray();

            if (references.All(reference => (string?)reference.Attribute("Include") != specification)

                // WHY: tests/Directory.Build.props makes exactly the projects named *.Tests test applications.
                || project.EndsWith(".Tests.csproj", StringComparison.Ordinal))
            {
                continue;
            }

            consumers.Add(Relative(root, project));
            if (references.Any(reference => (string?)reference.Attribute("Include") == runner))
            {
                errors.Add(
                    $"{Relative(root, project)}: non-test specification consumers must not reference a test runner.");
            }
        }

        var expected = new[]
        {
            "eng/tools/Doka.EntityFrameworkCore.MySql.SpecificationContract/Doka.EntityFrameworkCore.MySql.SpecificationContract.csproj",
            "tests/Doka.EntityFrameworkCore.MySql.SpecificationAdapters/SpecificationAdapters.csproj",
        };

        if (!consumers
            .Order(StringComparer.Ordinal)
            .SequenceEqual(expected, StringComparer.Ordinal))
        {
            errors.Add("Specification package consumers do not match the reviewed dependency boundary.");
        }
    }

    private static void ValidateTestRunnerBoundary(
        string root,
        List<string> errors
    )
    {
        var runner = File.ReadAllText(Path.Combine(root, "eng", "testing", "test.sh"));
        foreach (var project in new[]
            {
                "Doka.EntityFrameworkCore.MySql.Tests",
                "Doka.EntityFrameworkCore.MySql.Functional.Tests",
                "Doka.EntityFrameworkCore.MySql",
                "Doka.EntityFrameworkCore.MySql.NetTopologySuite",
                "Doka.EntityFrameworkCore.MySql.SpecificationContract",
                "Doka.EntityFrameworkCore.MySql.TestUtilities",
                "SpecificationAdapters",
            })
        {
            if (!runner.Contains($"\"{project}\"", StringComparison.Ordinal))
            {
                errors.Add($"eng/testing/test.sh: restore completeness omits '{project}'.");
            }
        }

        foreach (var restoreArtifact in new[]
            {
                "${project_obj}/project.assets.json",
                "${project_obj}/${project_name}.csproj.nuget.g.props",
                "${project_obj}/${project_name}.csproj.nuget.g.targets",
            })
        {
            if (!runner.Contains(restoreArtifact, StringComparison.Ordinal))
            {
                errors.Add($"eng/testing/test.sh: restore completeness omits '{restoreArtifact}'.");
            }
        }
    }

    private static void ValidateReferencedScripts(
        string root,
        List<string> errors
    )
    {
        var surfaces = Directory
            .EnumerateFiles(Path.Combine(root, "eng"), "*.sh", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(root, ".github", "workflows"), "*.yml"));

        foreach (var surface in surfaces)
        {
            foreach (Match match in ReferencedShellScript()
                .Matches(File.ReadAllText(surface)))
            {
                var relative = match.Groups[1].Value;
                if (!File.Exists(Path.Combine(root, relative)))
                {
                    errors.Add($"{Relative(root, surface)}: referenced script '{relative}' is missing.");
                }
            }
        }
    }

    private static string Relative(
        string root,
        string path
    ) => Path
        .GetRelativePath(root, path)
        .Replace('\\', '/');

    [GeneratedRegex("\\$\\{[^}\\n]*(?:,,|\\^\\^)[^}\\n]*\\}")]
    private static partial Regex BashCaseConversion();

    [GeneratedRegex("(?:bash|exec)\\s+[\"']?(?:\\./)?(eng/[\\w./-]+[.]sh)")]
    private static partial Regex ReferencedShellScript();
}
