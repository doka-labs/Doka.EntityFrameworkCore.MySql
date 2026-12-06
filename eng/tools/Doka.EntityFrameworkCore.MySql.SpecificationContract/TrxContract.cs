namespace Doka.EntityFrameworkCore.MySql.SpecificationContract;

/// <summary>
/// Compares the specification results of a TRX file with the discovery contract and the D-021 dispositions by
/// their counts.
/// </summary>
/// <remarks>
/// WHY: The comparison does not match test names. A reporter may change how it writes special characters in a
/// name, and such a change must not fail a run whose tests passed. The discovery check before the run compares
/// the exact test IDs; the log of the run names every skipped test with its disposition.
/// </remarks>
internal static class TrxContract
{
    private const int DispositionSchemaVersion = 2;

    /// <summary>
    /// Validates one target's TRX result set against its version-bound discovery contract.
    /// </summary>
    internal static TrxContractReport Validate(
        DiscoveryContractDocument discovery,
        string target,
        IEnumerable<string> trxPaths,
        string dispositionPath
    )
    {
        List<string> errors = [];
        var expectation = discovery.Targets.FirstOrDefault(item => item.Target == target);
        if (expectation is null)
        {
            return new TrxContractReport(0, 0, 0, 0, [$"Unknown discovery target '{target}'."]);
        }

        var outcomes = trxPaths
            .SelectMany(ReadSpecificationOutcomes)
            .ToArray();

        var permittedNotExecuted = LoadPermittedNotExecuted(dispositionPath, discovery, target, errors);
        var passed = outcomes.Count(static outcome => outcome == "Passed");
        var notExecuted = outcomes.Count(static outcome => outcome is "NotExecuted" or "Skipped");
        var failed = outcomes.Length - passed - notExecuted;

        if (outcomes.Length != expectation.TestIds.Count)
        {
            errors.Add(
                $"TRX contains {outcomes.Length} specification results, "
                + $"but the discovery contract expects {expectation.TestIds.Count}.");
        }

        if (failed > 0)
        {
            errors.Add($"TRX contains {failed} specification results that neither passed nor were skipped.");
        }

        if (notExecuted != permittedNotExecuted.Count)
        {
            errors.Add(
                $"TRX reports {notExecuted} skipped specification tests, "
                + $"but the dispositions declare {permittedNotExecuted.Count} for '{target}'. "
                + "The log of the run names every skipped test with its disposition.");
        }

        return new TrxContractReport(outcomes.Length, passed, notExecuted, failed, errors);
    }

    /// <summary>Reads the outcome of every specification result; other live tests share the file.</summary>
    private static IEnumerable<string> ReadSpecificationOutcomes(
        string path
    ) => XDocument
        .Load(path, LoadOptions.None)
        .Descendants()
        .Where(static element => element.Name.LocalName == "UnitTestResult")
        .Where(element => RequiredAttribute(element, "testName", path)
            .StartsWith(DiscoveryContract.SpecificationTestPrefix, StringComparison.Ordinal))
        .Select(element => RequiredAttribute(element, "outcome", path));

    /// <summary>Requires one explicit XML attribute rather than inferring missing metadata.</summary>
    private static string RequiredAttribute(
        XElement element,
        string name,
        string path
    ) => (string?)element.Attribute(name)
        ?? throw new InvalidDataException($"TRX result in '{path}' has no {name}.");

    private static HashSet<string> LoadPermittedNotExecuted(
        string dispositionPath,
        DiscoveryContractDocument discovery,
        string target,
        List<string> errors
    )
    {
        using var document = JsonDocument.Parse(File.ReadAllText(dispositionPath));
        var permitted = new HashSet<string>(StringComparer.Ordinal);
        var root = document.RootElement;
        if (!root.TryGetProperty("schemaVersion", out var schemaVersion)
            || schemaVersion.GetInt32() != DispositionSchemaVersion)
        {
            errors.Add($"Disposition schema must be {DispositionSchemaVersion}.");
        }

        foreach (var disposition in root
            .GetProperty("activeDispositions")
            .EnumerateArray())
        {
            var targets = disposition
                .GetProperty("targets")
                .EnumerateArray()
                .Select(element => element.GetString()!)
                .ToArray();

            var dispositionId = disposition
                .GetProperty("id")
                .GetString()!;

            var suite = disposition
                .GetProperty("suite")
                .GetString();

            var fixture = disposition
                .GetProperty("fixture")
                .GetString();

            if (string.IsNullOrWhiteSpace(suite)
                || string.IsNullOrWhiteSpace(fixture))
            {
                errors.Add($"Disposition '{dispositionId}' requires a suite and fixture.");
                continue;
            }

            if (!disposition.TryGetProperty("discoveredTestIds", out var discoveredIds))
            {
                errors.Add($"Disposition '{dispositionId}' has no discoveredTestIds contract.");
                continue;
            }

            var ids = discoveredIds
                .EnumerateArray()
                .Select(element => element.GetString()!)
                .ToArray();

            if (ids.Length == 0)
            {
                errors.Add($"Disposition '{dispositionId}' has no exact discovered test IDs.");
            }

            var methodNames = disposition
                .GetProperty("testMethods")
                .EnumerateArray()
                .Select(element => element.GetString()!)
                .Select(method => method[(method.IndexOf('.', StringComparison.Ordinal) + 1)..])
                .ToArray();

            ValidateDispositionIds(dispositionId, fixture, ids, methodNames, errors);
            ValidateDispositionTargets(dispositionId, targets, ids, discovery, errors);

            if (targets.Contains(target, StringComparer.Ordinal))
            {
                // WHY: Keep set insertion and conflicting-disposition rejection outside a stateful LINQ predicate.
                // ReSharper disable once LoopCanBeConvertedToQuery
                foreach (var id in ids)
                {
                    if (!permitted.Add(id))
                    {
                        errors.Add($"Discovery ID '{id}' is claimed by multiple active dispositions.");
                    }
                }
            }
        }

        return permitted;
    }

    /// <summary>Requires the discovered IDs of a disposition to be unique, to belong to its fixture and to match its declared methods both ways.</summary>
    private static void ValidateDispositionIds(
        string dispositionId,
        string fixture,
        string[] ids,
        string[] methodNames,
        List<string> errors
    )
    {
        // WHY: Keep each duplicate's group key attached to its disposition diagnostic.
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var duplicate in ids
            .GroupBy(id => id, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key))
        {
            errors.Add($"Disposition '{dispositionId}' repeats discovery ID '{duplicate}'.");
        }

        foreach (var id in ids)
        {
            if (!id.StartsWith($"{fixture}.", StringComparison.Ordinal))
            {
                errors.Add(
                    $"Disposition '{dispositionId}' discovery ID '{id}' does not belong "
                    + $"to fixture '{fixture}'.");
            }

            if (methodNames.All(method => !IsMethodDisplayId(id, method)))
            {
                errors.Add(
                    $"Disposition '{dispositionId}' discovery ID '{id}' has no matching " + "testMethods entry.");
            }
        }

        // WHY: Preserve one explicit diagnostic for each declared method without an exact display ID.
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var methodName in methodNames)
        {
            if (ids.All(id => !IsMethodDisplayId(id, methodName)))
            {
                errors.Add(
                    $"Disposition '{dispositionId}' method '{methodName}' has no exact " + "discovered test ID.");
            }
        }
    }

    /// <summary>Requires every target of a disposition to be known and to contain each of its discovered IDs.</summary>
    private static void ValidateDispositionTargets(
        string dispositionId,
        string[] targets,
        string[] ids,
        DiscoveryContractDocument discovery,
        List<string> errors
    )
    {
        foreach (var dispositionTarget in targets)
        {
            var targetExpectation = discovery.Targets.FirstOrDefault(item => item.Target == dispositionTarget);
            if (targetExpectation is null)
            {
                errors.Add($"Disposition '{dispositionId}' references unknown target " + $"'{dispositionTarget}'.");
                continue;
            }

            // WHY: Retain the selected target in each individual missing-ID diagnostic.
            // ReSharper disable once LoopCanBeConvertedToQuery
            foreach (var id in ids)
            {
                if (!targetExpectation.TestIds.Contains(id, StringComparer.Ordinal))
                {
                    errors.Add(
                        $"Disposition '{dispositionId}' references discovery ID '{id}' "
                        + $"which is absent for target '{dispositionTarget}'.");
                }
            }
        }
    }

    private static bool IsMethodDisplayId(
        string testId,
        string methodName
    )
    {
        var marker = $".{methodName}";
        var methodStart = testId.LastIndexOf(marker, StringComparison.Ordinal);
        if (methodStart < 0)
        {
            return false;
        }

        var suffix = methodStart + marker.Length;
        return suffix == testId.Length || testId[suffix] == '(';
    }
}
