namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification;

public partial class SpecDispositionContractTests
{
    /// <summary>
    /// Prevents an upstream <c>Skip</c> from entering the provider matrix without a
    /// provider-owned activation or an executable disposition.
    /// </summary>
    [Fact]
    public void Specification_types_do_not_inherit_upstream_skips()
    {
        // Arrange
        using var ledger = LoadLedger();
        var dispositionedInheritedMethods = ledger
            .RootElement
            .GetProperty("activeDispositions")
            .EnumerateArray()
            .SelectMany(InheritedUpstreamMethods)
            .ToHashSet(StringComparer.Ordinal);

        // Act
        var inheritedSkips = typeof(SpecDispositionContractTests)
            .Assembly
            .GetTypes()
            .Where(type =>
                type is { IsClass: true, IsAbstract: false }
                && type.Namespace?.StartsWith(
                    "Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification",
                    StringComparison.Ordinal)
                == true)
            .SelectMany(type => type
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(method => method.DeclaringType?.Assembly != typeof(SpecDispositionContractTests).Assembly)
                .Where(method => method
                    .GetCustomAttributes<FactAttribute>(inherit: false)
                    .Any(attribute => !string.IsNullOrWhiteSpace(attribute.Skip)))
                .Select(method => new
                {
                    ProviderType = type,
                    Method = method,
                }))
            .Where(item => !MatchesInheritedDisposition(item.ProviderType, item.Method, dispositionedInheritedMethods))
            .OrderBy(item => item.ProviderType.FullName, StringComparer.Ordinal)
            .ThenBy(item => item.Method.Name, StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.True(
            inheritedSkips.Length == 0,
            "Provider specification types inherit upstream skips:"
            + Environment.NewLine
            + string.Join(
                Environment.NewLine,
                inheritedSkips.Select(item => FormatInheritedSkip(item.ProviderType, item.Method))));
    }

    /// <summary>
    /// Prevents provider metadata from adding a second xUnit fact or theory attribute to an
    /// inherited EF Core specification test.
    /// </summary>
    [Fact]
    public void Specification_methods_expose_at_most_one_xunit_test_attribute()
    {
        // Act
        var duplicateTestAttributes = SpecificationMethods()
            .Select(method => new
            {
                Method = method,
                Attributes = method
                    .GetCustomAttributes<FactAttribute>(inherit: true)
                    .ToArray(),
            })
            .Where(item => item.Attributes.Length > 1)
            .OrderBy(item => item.Method.DeclaringType!.FullName, StringComparer.Ordinal)
            .ThenBy(item => item.Method.Name, StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.True(
            duplicateTestAttributes.Length == 0,
            "Specification methods expose multiple xUnit test attributes:"
            + Environment.NewLine
            + string.Join(
                Environment.NewLine,
                duplicateTestAttributes.Select(item =>
                    $"{item.Method.DeclaringType!.FullName}.{item.Method.Name}: "
                    + string.Join(
                        ", ",
                        item.Attributes.Select(attribute => attribute.GetType()
                            .Name)))));
    }

    /// <summary>
    /// Reconciles every executable engine skip, upstream-framework skip, and explicit
    /// not-applicable skip against its exact ledger ID, method name, and target set.
    /// </summary>
    [Fact]
    public void Executable_skips_match_the_disposition_ledger()
    {
        // Arrange
        using var document = LoadLedger();
        var dispositions = document
            .RootElement
            .GetProperty("activeDispositions")
            .EnumerateArray()
            .ToArray();

        var engineDispositions = dispositions
            .Where(disposition => RequiredString(disposition, "classification") == "engine-limitation")
            .ToDictionary(
                disposition => RequiredString(disposition, "id"),
                disposition => disposition,
                StringComparer.Ordinal);

        var frameworkDispositions = dispositions
            .Where(disposition =>
                RequiredString(disposition, "classification") == "framework-limitation")
            .ToDictionary(
                disposition => RequiredString(disposition, "id"),
                disposition => disposition,
                StringComparer.Ordinal);

        var notApplicableDispositions = dispositions
            .Where(disposition => RequiredString(disposition, "classification") == "not-applicable")
            .ToArray();

        var methods = SpecificationMethods();
        var executableEngineTheorySkips = methods
            .Select(method => new
            {
                Method = method,
                Disposition = method.GetCustomAttribute<SpecEngineLimitationTheoryAttribute>(
                    inherit: false),
            })
            .Where(item => item.Disposition is not null)
            .Select(item => new
            {
                item.Method,
                item.Disposition!.DispositionId,
                item.Disposition.UnsupportedTargets,
            });

        var executableEngineFactSkips = methods
            .Select(method => new
            {
                Method = method,
                Disposition = method.GetCustomAttribute<SpecEngineLimitationFactAttribute>(
                    inherit: false),
            })
            .Where(item => item.Disposition is not null)
            .Select(item => new
            {
                item.Method,
                item.Disposition!.DispositionId,
                item.Disposition.UnsupportedTargets,
            });

        var executableEngineSkips = executableEngineTheorySkips
            .Concat(executableEngineFactSkips)
            .ToArray();

        List<string> actualEngineMethods = [];
        foreach (var item in executableEngineSkips)
        {
            Assert.True(
                engineDispositions.TryGetValue(item.DispositionId, out var disposition),
                $"Engine disposition '{item.DispositionId}' is absent from the ledger.");

            var methodName = LedgerMethodName(item.Method);
            actualEngineMethods.Add(methodName);

            Assert.Contains(methodName, StringValues(disposition.GetProperty("testMethods")));
            Assert.Equal(
                StringValues(disposition.GetProperty("targets"))
                    .OrderBy(value => value, StringComparer.Ordinal),
                item.UnsupportedTargets.OrderBy(value => value, StringComparer.Ordinal));
        }

        // Act
        var documentedEngineMethods = engineDispositions
            .Values
            .SelectMany(disposition => StringValues(disposition.GetProperty("testMethods")))
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.Equal(documentedEngineMethods, actualEngineMethods.OrderBy(value => value, StringComparer.Ordinal));

        var executableFrameworkTheorySkips = methods
            .Select(method => new
            {
                Method = method,
                Disposition = method.GetCustomAttribute<SpecFrameworkLimitationTheoryAttribute>(
                    inherit: false),
            })
            .Where(item => item.Disposition is not null)
            .Select(item => new
            {
                item.Method,
                item.Disposition!.DispositionId,
            });

        var executableFrameworkFactSkips = methods
            .Select(method => new
            {
                Method = method,
                Disposition = method.GetCustomAttribute<SpecFrameworkLimitationFactAttribute>(
                    inherit: false),
            })
            .Where(item => item.Disposition is not null)
            .Select(item => new
            {
                item.Method,
                item.Disposition!.DispositionId,
            });

        var executableFrameworkSkips = executableFrameworkTheorySkips
            .Concat(executableFrameworkFactSkips)
            .ToArray();

        List<string> actualFrameworkMethods = [];
        foreach (var item in executableFrameworkSkips)
        {
            Assert.True(
                frameworkDispositions.TryGetValue(item.DispositionId, out var disposition),
                $"Framework disposition '{item.DispositionId}' is absent from the ledger.");

            var methodName = LedgerMethodName(item.Method);
            actualFrameworkMethods.Add(methodName);

            Assert.Contains(methodName, StringValues(disposition.GetProperty("testMethods")));
        }

        var documentedFrameworkMethods = frameworkDispositions
            .Values
            .SelectMany(disposition => StringValues(disposition.GetProperty("testMethods")))
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        var inheritedUpstreamFrameworkMethods = frameworkDispositions
            .Values
            .SelectMany(InheritedUpstreamMethods)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        Assert.All(
            inheritedUpstreamFrameworkMethods,
            method => Assert.Contains(method, documentedFrameworkMethods));

        Assert.Equal(
            documentedFrameworkMethods
                .Except(inheritedUpstreamFrameworkMethods, StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal),
            actualFrameworkMethods.OrderBy(value => value, StringComparer.Ordinal));

        var explicitSkippedFacts = methods
            .Select(method => new
            {
                Method = method,
                Attribute = method
                    .GetCustomAttributes<FactAttribute>(inherit: false)
                    .SingleOrDefault(attribute =>
                        attribute.GetType() == typeof(FactAttribute)
                        && !string.IsNullOrWhiteSpace(attribute.Skip)),
            })
            .Where(item => item.Attribute is not null)
            .ToArray();

        List<string> actualNotApplicableMethods = [];
        foreach (var item in explicitSkippedFacts)
        {
            var methodName = LedgerMethodName(item.Method);
            actualNotApplicableMethods.Add(methodName);

            var matchingDisposition = Assert.Single(
                notApplicableDispositions,
                disposition =>
                    StringValues(disposition.GetProperty("testMethods"))
                        .Contains(
                            methodName,
                            StringComparer.Ordinal));

            var dispositionId = RequiredString(matchingDisposition, "id");

            Assert.Contains(
                $"[spec-not-applicable:{dispositionId}]",
                item.Attribute!.Skip!,
                StringComparison.Ordinal);
        }

        var documentedNotApplicableMethods = notApplicableDispositions
            .SelectMany(disposition => StringValues(disposition.GetProperty("testMethods")))
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            documentedNotApplicableMethods,
            actualNotApplicableMethods.OrderBy(value => value, StringComparer.Ordinal));
    }

    private static MethodInfo[] SpecificationMethods() =>
    [
        .. typeof(SpecDispositionContractTests)
            .Assembly
            .GetTypes()
            .Where(type =>
                type.IsClass
                && type.Namespace?.StartsWith(
                    "Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification",
                    StringComparison.Ordinal)
                == true)
            .SelectMany(type => type.GetMethods(
                BindingFlags.Instance
                | BindingFlags.Public
                | BindingFlags.DeclaredOnly)),
    ];

    private static string LedgerMethodName(
        MethodInfo method
    ) => $"{method.DeclaringType!.Name}.{method.Name}";

    private static string FormatInheritedSkip(
        Type providerType,
        MethodInfo method
    ) => string.Join(
        "|",
        providerType.FullName,
        method.ReturnType.FullName,
        method.Name,
        string.Join(
            ",",
            method
                .GetParameters()
                .Select(parameter => $"{parameter.ParameterType.FullName} {parameter.Name}")));

    private static bool MatchesInheritedDisposition(
        Type providerType,
        MethodInfo method,
        IReadOnlySet<string> dispositionedMethods
    )
    {
        foreach (var identifier in dispositionedMethods)
        {
            var separator = identifier.LastIndexOf('.');
            if (separator < 0
                || identifier[(separator + 1)..] != method.Name)
            {
                continue;
            }

            var declaringTypeName = identifier[..separator];
            for (var type = providerType; type is not null; type = type.BaseType)
            {
                if (type.Name == declaringTypeName)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsMethodDisplayId(
        string testId,
        string methodIdentifier
    )
    {
        var declaringTypeSeparator = methodIdentifier.LastIndexOf('.');
        if (declaringTypeSeparator < 0)
        {
            return false;
        }

        var declaringTypeName = methodIdentifier[..declaringTypeSeparator];
        var methodName = methodIdentifier[(declaringTypeSeparator + 1)..];
        var marker = $".{methodName}";
        var methodStart = testId.LastIndexOf(marker, StringComparison.Ordinal);
        if (methodStart < 0)
        {
            return false;
        }

        var suffix = methodStart + marker.Length;
        if (suffix != testId.Length
            && testId[suffix] != '(')
        {
            return false;
        }

        var testType = typeof(SpecDispositionContractTests)
            .Assembly
            .GetType(testId[..methodStart]);

        while (testType is not null)
        {
            if (testType.Name == declaringTypeName)
            {
                return true;
            }

            testType = testType.BaseType;
        }

        return false;
    }

    private static IReadOnlyList<string> InheritedUpstreamMethods(
        JsonElement disposition
    )
    {
        if (disposition.TryGetProperty("execution", out var execution)
            && execution.GetString() == "inherited-upstream-skip")
        {
            return StringValues(disposition.GetProperty("testMethods"));
        }

        return disposition.TryGetProperty(
            "inheritedUpstreamTestMethods",
            out var inheritedMethods)
            ? StringValues(inheritedMethods)
            : [];
    }
}
