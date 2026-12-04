namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification;

public partial class SpecDispositionContractTests
{
    /// <summary>
    /// Verifies schema invariants, a zero provider-gap budget, and complete primary-source
    /// evidence for every engine or upstream-framework restriction recorded in the ledger.
    /// </summary>
    [Fact]
    public void Ledger_has_zero_provider_gaps_and_complete_primary_source_evidence()
    {
        // Arrange
        using var document = LoadLedger();

        // Act
        var root = document.RootElement;

        // Assert
        Assert.Equal(
            2,
            root
                .GetProperty("schemaVersion")
                .GetInt32());

        Assert.Equal(
            0,
            root
                .GetProperty("policy")
                .GetProperty("providerGapBudget")
                .GetInt32());

        Assert.False(
            root
                .GetProperty("policy")
                .GetProperty("silentPassesPermitted")
                .GetBoolean());

        var supportedTargets = StringValues(root.GetProperty("supportedTargets"));

        Assert.NotEmpty(supportedTargets);
        Assert.Equal(
            supportedTargets.Length,
            supportedTargets
                .Distinct(StringComparer.Ordinal)
                .Count());

        var activeDispositions = root
            .GetProperty("activeDispositions")
            .EnumerateArray()
            .ToArray();

        var activeIds = activeDispositions
            .Select(disposition => RequiredString(disposition, "id"))
            .ToArray();

        Assert.Equal(
            activeIds.Length,
            activeIds
                .Distinct(StringComparer.Ordinal)
                .Count());

        var activeProviderGaps = activeDispositions
            .Where(disposition => RequiredString(disposition, "classification") == "provider-gap")
            .Select(disposition => RequiredString(disposition, "id"));

        Assert.Empty(activeProviderGaps);

        var documentedMethods = activeDispositions
            .SelectMany(disposition => StringValues(disposition.GetProperty("testMethods")))
            .ToArray();

        Assert.Equal(
            documentedMethods.Length,
            documentedMethods
                .Distinct(StringComparer.Ordinal)
                .Count());

        var documentedTestIds = activeDispositions
            .SelectMany(disposition => StringValues(disposition.GetProperty("discoveredTestIds")))
            .ToArray();

        Assert.Equal(
            documentedTestIds.Length,
            documentedTestIds
                .Distinct(StringComparer.Ordinal)
                .Count());

        foreach (var disposition in activeDispositions)
        {
            var classification = RequiredString(disposition, "classification");

            Assert.Contains(classification, s_activeClassifications);
            Assert.Contains(
                RequiredString(disposition, "suite"),
                s_supportedSuites);

            var fixture = RequiredString(disposition, "fixture");

            var targets = StringValues(disposition.GetProperty("targets"));

            Assert.NotEmpty(targets);
            Assert.All(targets, target => Assert.Contains(target, supportedTargets));
            Assert.NotEmpty(StringValues(disposition.GetProperty("testMethods")));
            var discoveredTestIds = StringValues(
                disposition.GetProperty("discoveredTestIds"));

            Assert.NotEmpty(discoveredTestIds);
            Assert.Equal(
                discoveredTestIds.Length,
                discoveredTestIds
                    .Distinct(StringComparer.Ordinal)
                    .Count());

            Assert.All(
                discoveredTestIds,
                testId => Assert.StartsWith(
                    $"{fixture}.",
                    testId,
                    StringComparison.Ordinal));

            Assert.False(string.IsNullOrWhiteSpace(RequiredString(disposition, "reevaluateWhen")));

            if (disposition.TryGetProperty("execution", out var execution))
            {
                Assert.Equal("inherited-upstream-skip", execution.GetString());
                Assert.Equal(
                    StringValues(disposition.GetProperty("testMethods"))
                        .OrderBy(value => value, StringComparer.Ordinal),
                    InheritedUpstreamMethods(disposition)
                        .OrderBy(value => value, StringComparer.Ordinal));
            }

            if (classification == "not-applicable")
            {
                Assert.False(string.IsNullOrWhiteSpace(RequiredString(disposition, "rationale")));
                continue;
            }

            if (classification == "engine-limitation")
            {
                ValidatePrimarySources(disposition, s_officialDatabaseVendorHosts);

                Assert.False(
                    string.IsNullOrWhiteSpace(
                        RequiredString(disposition, "providerWorkaroundAssessment")));

                ValidateProbe(
                    disposition,
                    targets,
                    "DOKA_SPEC_TEST_PROBE_ENGINE_LIMITS=true");

                continue;
            }

            Assert.Equal("framework-limitation", classification);
            ValidatePrimarySources(disposition, s_officialEfCoreHosts);
            ValidateFrameworkEvidence(disposition);

            Assert.False(
                string.IsNullOrWhiteSpace(
                    RequiredString(disposition, "frameworkBoundaryAssessment")));

            Assert.Equal(
                supportedTargets.OrderBy(value => value, StringComparer.Ordinal),
                targets.OrderBy(value => value, StringComparer.Ordinal));

            ValidateProbe(
                disposition,
                targets,
                "DOKA_SPEC_TEST_PROBE_FRAMEWORK_LIMITS=true");
        }

        foreach (var workaround in root
            .GetProperty("providerWorkarounds")
            .EnumerateArray())
        {
            Assert.Equal("implemented", RequiredString(workaround, "status"));
            Assert.NotEmpty(StringValues(workaround.GetProperty("targets")));
            Assert.NotEmpty(StringValues(workaround.GetProperty("testMethods")));
            Assert.False(string.IsNullOrWhiteSpace(RequiredString(workaround, "implementation")));
            Assert.False(string.IsNullOrWhiteSpace(RequiredString(workaround, "verification")));
            ValidatePrimarySources(workaround, s_officialDatabaseVendorHosts);
        }
    }

    /// <summary>
    /// Reconciles every disposition with each active version-bound discovery contract so a
    /// new Theory row or renamed test cannot inherit a waiver from another EF Core graph.
    /// </summary>
    [Fact]
    public void Disposition_ids_match_active_version_bound_discovery_contracts()
    {
        // Arrange
        using var ledger = LoadLedger();
        var dispositions = ledger
            .RootElement
            .GetProperty("activeDispositions")
            .EnumerateArray()
            .ToArray();

        var contractsDirectory = Path.Combine(
            FindRepositoryRoot(),
            "tests",
            "Doka.EntityFrameworkCore.MySql.Functional.Tests",
            "Specification",
            "Contracts");

        using var baseline = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(contractsDirectory, "SpecSuiteBaseline.json")));

        // Act
        var contractPaths = StringValues(baseline.RootElement.GetProperty("efCoreVersions"))
            .Select(version => Path.Combine(contractsDirectory, $"SpecDiscovery.{version}.json"))
            .OrderBy(static path => path, StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.NotEmpty(contractPaths);
        Assert.All(
            contractPaths,
            path => Assert.True(File.Exists(path), $"Missing discovery contract '{path}'."));

        foreach (var contractPath in contractPaths)
        {
            using var contract = JsonDocument.Parse(File.ReadAllText(contractPath));
            foreach (var target in contract
                .RootElement
                .GetProperty("targets")
                .EnumerateArray())
            {
                var targetName = RequiredString(target, "target");
                var targetTestIds = StringValues(target.GetProperty("testIds"));
                foreach (var disposition in dispositions.Where(item => StringValues(item.GetProperty("targets"))
                    .Contains(
                        targetName,
                        StringComparer.Ordinal)))
                {
                    var fixture = RequiredString(disposition, "fixture");
                    var methodIdentifiers = StringValues(disposition.GetProperty("testMethods"));
                    var expected = targetTestIds
                        .Where(testId =>
                            testId.StartsWith($"{fixture}.", StringComparison.Ordinal)
                            && methodIdentifiers.Any(methodIdentifier => IsMethodDisplayId(
                                testId,
                                methodIdentifier)))
                        .OrderBy(value => value, StringComparer.Ordinal)
                        .ToArray();

                    var actual = StringValues(disposition.GetProperty("discoveredTestIds"))
                        .OrderBy(value => value, StringComparer.Ordinal)
                        .ToArray();

                    Assert.Equal(expected, actual);
                }
            }
        }
    }

    private static string[] StringValues(
        JsonElement array
    ) =>
    [
        .. array
            .EnumerateArray()
            .Select(element => element.GetString()!),
    ];

    private static string RequiredString(
        JsonElement element,
        string propertyName
    )
    {
        var value = element
            .GetProperty(propertyName)
            .GetString();

        Assert.False(string.IsNullOrWhiteSpace(value));
        return value;
    }

    private static void ValidatePrimarySources(
        JsonElement disposition,
        IReadOnlyCollection<string> allowedHosts
    )
    {
        var dispositionId = RequiredString(disposition, "id");
        var sources = disposition
            .GetProperty("primarySources")
            .EnumerateArray()
            .ToArray();

        Assert.NotEmpty(sources);

        foreach (var source in sources)
        {
            Assert.False(string.IsNullOrWhiteSpace(RequiredString(source, "publisher")));
            Assert.False(string.IsNullOrWhiteSpace(RequiredString(source, "title")));
            Assert.False(string.IsNullOrWhiteSpace(RequiredString(source, "supports")));

            var url = new Uri(RequiredString(source, "url"), UriKind.Absolute);

            Assert.Equal(Uri.UriSchemeHttps, url.Scheme);
            Assert.Contains(url.Host, allowedHosts);

            var retrievedAtText = RequiredString(source, "retrievedAt");

            Assert.True(
                DateOnly.TryParseExact(
                    retrievedAtText,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var retrievedAt),
                $"Disposition '{dispositionId}' has invalid retrievedAt '{retrievedAtText}'.");

            Assert.True(
                retrievedAt <= DateOnly.FromDateTime(DateTime.UtcNow),
                $"Disposition '{dispositionId}' has a future retrieval date.");
        }
    }

    private static void ValidateFrameworkEvidence(
        JsonElement disposition
    )
    {
        var sources = disposition
            .GetProperty("primarySources")
            .EnumerateArray()
            .Select(source => new Uri(
                RequiredString(source, "url"),
                UriKind.Absolute).AbsolutePath)
            .ToArray();

        var evidenceKind = disposition.TryGetProperty(
            "evidenceKind",
            out var evidenceKindProperty)
            ? evidenceKindProperty.GetString()
            : "issue";

        if (evidenceKind == "issue")
        {
            Assert.All(
                sources,
                source => Assert.StartsWith(
                    "/dotnet/efcore/issues/",
                    source,
                    StringComparison.Ordinal));

            return;
        }

        Assert.Equal("source-contract", evidenceKind);
        Assert.Contains(
            sources,
            source => source.StartsWith(
                    "/dotnet/efcore/blob/v",
                    StringComparison.Ordinal)
                && source.Contains(
                    "/test/",
                    StringComparison.Ordinal));

        Assert.Contains(
            sources,
            source => source.StartsWith(
                    "/dotnet/efcore/blob/v",
                    StringComparison.Ordinal)
                && source.Contains(
                    "/src/",
                    StringComparison.Ordinal));
    }

    private static void ValidateProbe(
        JsonElement disposition,
        IReadOnlyCollection<string> targets,
        string requiredEnvironmentSetting
    )
    {
        var probe = disposition.GetProperty("probe");

        Assert.False(string.IsNullOrWhiteSpace(RequiredString(probe, "performedAt")));
        Assert.Contains(
            requiredEnvironmentSetting,
            RequiredString(probe, "command"),
            StringComparison.Ordinal);

        var observedTargets = probe
            .GetProperty("observations")
            .EnumerateArray()
            .Select(observation =>
            {
                Assert.False(string.IsNullOrWhiteSpace(RequiredString(observation, "result")));
                return RequiredString(observation, "target");
            })
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(targets.OrderBy(value => value, StringComparer.Ordinal), observedTargets);
    }
}
