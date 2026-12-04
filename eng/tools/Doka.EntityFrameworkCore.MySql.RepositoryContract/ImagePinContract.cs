namespace Doka.EntityFrameworkCore.MySql.RepositoryContract;

internal static partial class ImagePinContract
{
    private const string ComposePath = "docker/compose.yml";

    private const string CSharpPath =
        "tests/Doka.EntityFrameworkCore.MySql.TestUtilities/TestDatabaseImages.cs";

    private static readonly Dictionary<string, string> s_services =
        new(StringComparer.Ordinal)
        {
            ["mysql84"] = "mysql84",
            ["mysql97"] = "mysql97",
            ["mariadb1011"] = "mariadb1011",
            ["mariadb114"] = "mariadb114",
            ["mariadb118"] = "mariadb118",
            ["mariadb123"] = "mariadb123",
        };

    private static readonly Dictionary<string, string> s_supportedLines =
        new(StringComparer.Ordinal)
        {
            ["mysql84"] = "mysql:8.4",
            ["mysql97"] = "mysql:9.7",
            ["mariadb1011"] = "mariadb:10.11",
            ["mariadb114"] = "mariadb:11.4",
            ["mariadb118"] = "mariadb:11.8",
            ["mariadb123"] = "mariadb:12.3",
        };

    private static readonly Dictionary<string, Dictionary<string, int>> s_mirrors =
        new(StringComparer.Ordinal)
        {
            // WHY: Workflow recipes now resolve native pins; any future literal must still match compose.
            [".github/workflows/ci.yml"] = new Dictionary<string, int>(StringComparer.Ordinal),
            [".github/workflows/quality-gates.yml"] = new Dictionary<string, int>(StringComparer.Ordinal),
        };

    // WHY: Dependabot updates only docker/compose.yml. A copy of a pin anywhere else would make every image
    // update fail until someone carries it over by hand, so this file must read the pins and hold none.
    private static readonly string[] s_pinFreeFiles = [CSharpPath];

    public static IReadOnlyList<ContractError> Validate(
        string repositoryRoot
    )
    {
        List<ContractError> errors = [];
        var expected = ReadComposePins(repositoryRoot, errors);
        if (errors.Count > 0)
        {
            return errors;
        }

        var byLine = expected.Values.ToDictionary(ReleaseLine, StringComparer.Ordinal);
        foreach (var (relativePath, requiredCounts) in s_mirrors)
        {
            var references = ReferencesIn(repositoryRoot, relativePath, errors);
            var seenCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var reference in references)
            {
                if (!DigestPinPattern()
                    .IsMatch(reference))
                {
                    errors.Add(
                        new ContractError(
                            relativePath,
                            null,
                            $"References {reference} without a digest."));

                    continue;
                }

                var line = ReleaseLine(reference);
                if (!byLine.TryGetValue(line, out var expectedReference))
                {
                    errors.Add(
                        new ContractError(
                            relativePath,
                            null,
                            $"References {reference}, which {ComposePath} does not pin."));

                    continue;
                }

                seenCounts[line] = seenCounts.GetValueOrDefault(line) + 1;
                if (reference != expectedReference)
                {
                    errors.Add(
                        new ContractError(
                            relativePath,
                            null,
                            $"References {reference}, but {ComposePath} pins {expectedReference}."));
                }
            }

            foreach (var (target, count) in requiredCounts)
            {
                var line = ReleaseLine(expected[target]);
                var seen = seenCounts.GetValueOrDefault(line);
                if (seen != count)
                {
                    errors.Add(
                        new ContractError(
                            relativePath,
                            null,
                            $"References {line} {seen} time(s), expected {count}."));
                }
            }
        }

        foreach (var relativePath in s_pinFreeFiles)
        {
            foreach (var reference in ReferencesIn(repositoryRoot, relativePath, errors))
            {
                errors.Add(
                    new ContractError(
                        relativePath,
                        null,
                        $"Holds its own image reference {reference}; {ComposePath} is the only place that pins images."));
            }
        }

        return errors;
    }

    private static Dictionary<string, string> ReadComposePins(
        string root,
        List<ContractError> errors
    )
    {
        var path = Path.Combine(root, ComposePath);
        if (!File.Exists(path))
        {
            errors.Add(new ContractError(ComposePath, null, "File is missing."));
            return [];
        }

        var pins = new Dictionary<string, string>(StringComparer.Ordinal);
        string? service = null;
        foreach (var line in File.ReadLines(path))
        {
            var serviceMatch = ServicePattern()
                .Match(line);

            if (serviceMatch.Success)
            {
                service = serviceMatch.Groups["service"].Value;
                continue;
            }

            var imageMatch = ImagePattern()
                .Match(line);

            if (!imageMatch.Success
                || service is null
                || !s_services.TryGetValue(service, out var target))
            {
                continue;
            }

            pins[target] = imageMatch.Groups["image"].Value;
            service = null;
        }

        // WHY: Keep each missing image attached to its source-specific contract diagnostic.
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var target in s_services.Values.Except(pins.Keys, StringComparer.Ordinal))
        {
            errors.Add(
                new ContractError(
                    ComposePath,
                    null,
                    $"Declares no image for '{target}'."));
        }

        foreach (var (target, pin) in pins)
        {
            if (!DigestPinPattern()
                .IsMatch(pin))
            {
                errors.Add(
                    new ContractError(
                        ComposePath,
                        null,
                        $"Pins '{target}' as '{pin}', which carries no digest."));

                continue;
            }

            var releaseLine = ReleaseLine(pin);
            if (releaseLine != s_supportedLines[target])
            {
                errors.Add(
                    new ContractError(
                        ComposePath,
                        null,
                        $"Pins '{target}' on {releaseLine}, but the provider supports "
                        + $"{s_supportedLines[target]}."));
            }
        }

        return pins;
    }

    private static string[] ReferencesIn(
        string root,
        string relativePath,
        List<ContractError> errors
    )
    {
        var path = Path.Combine(root, relativePath);
        if (!File.Exists(path))
        {
            errors.Add(new ContractError(relativePath, null, "File is missing."));
            return [];
        }

        return AnyReferencePattern()
            .Matches(File.ReadAllText(path))
            .Select(static match => match.Value)

            // WHY: Keep the eager array snapshot explicit at this validation boundary.
            // ReSharper disable once UseCollectionExpression
            .ToArray();
    }

    private static string ReleaseLine(
        string reference
    )
    {
        var match = ReferenceHeadPattern()
            .Match(reference);

        if (!match.Success)
        {
            return reference;
        }

        var version = match
            .Groups["version"]
            .Value
            .Split('.');

        return $"{match.Groups["name"].Value}:{string.Join('.', version.Take(2))}";
    }

    [GeneratedRegex(
        "(?<![0-9A-Za-z.-])(?:mysql|mariadb):[0-9][^\\s\"',;}\\]]*",
        RegexOptions.CultureInvariant)]
    private static partial Regex AnyReferencePattern();

    [GeneratedRegex(
        "^(?:mysql|mariadb):[0-9][0-9A-Za-z.-]*@sha256:[0-9a-f]{64}$",
        RegexOptions.CultureInvariant)]
    private static partial Regex DigestPinPattern();

    [GeneratedRegex(
        "^(?<name>mysql|mariadb):(?<version>[0-9][0-9A-Za-z.-]*)",
        RegexOptions.CultureInvariant)]
    private static partial Regex ReferenceHeadPattern();

    [GeneratedRegex("^  (?<service>[a-z0-9-]+):\\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex ServicePattern();

    [GeneratedRegex("^\\s+image:\\s*(?<image>\\S+)\\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex ImagePattern();
}
