using Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;
using Xunit.v3;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification;

/// <summary>
/// Enforces the provider-completeness contract from ADR D-021 without requiring a live
/// database. The tests reconcile executable skips with the machine-readable disposition
/// ledger and reject undocumented or provider-owned gaps.
/// </summary>
[Trait("Category", "Spec")]
public partial class SpecDispositionContractTests
{
    private static readonly string[] s_activeClassifications =
    [
        "engine-limitation",
        "framework-limitation",
        "not-applicable",
    ];

    private static readonly string[] s_supportedSuites =
    [
        "bulk-updates",
        "change-tracking",
        "migrations",
        "model-building",
        "query",
        "query-json",
    ];

    private static readonly string[] s_officialDatabaseVendorHosts =
    [
        "bugs.mysql.com",
        "dev.mysql.com",
        "mariadb.com",
    ];

    private static readonly string[] s_officialEfCoreHosts =
    [
        "github.com",
    ];

    private static readonly string[] s_publicBoundaryHeadings =
    [
        "General LINQ window-function API",
        "`StringComparison` overloads in translated queries",
        "Database-local relational schemas",
        "MariaDB CTE data modification",
        "Compiled-query wrappers for raw SQL and temporal roots",
        "MariaDB temporal structural migrations",
        "MySQL emulated-temporal cascade actions",
    ];

    /// <summary>
    /// Keeps the runner-independent discovery default aligned with local execution.
    /// </summary>
    [Fact]
    public void Missing_specification_target_defaults_to_mariadb123()
    {
        // Arrange
        const string? configuredTarget = null;

        // Act
        var target = SpecTestTarget.Resolve(configuredTarget);

        // Assert
        Assert.Equal("mariadb123", target);
    }

    /// <summary>
    /// Guards patch-version inheritance chains in which an intermediate override carries
    /// no xUnit rows and the authoritative theory data lives on a more distant base.
    /// </summary>
    [Fact]
    public void Inherited_theory_data_uses_the_nearest_data_bearing_base_declaration()
    {
        // Arrange
        var method = typeof(ComplexNavigationsQueryMySqlTest).GetMethod(
            nameof(ComplexNavigationsQueryMySqlTest.SelectMany_subquery_with_custom_projection))!;

        // Act
        var dataDeclaration = TheoryDataInheritance.FindNearestDataDeclaration(method);

        // Assert
        Assert.NotNull(dataDeclaration);
        Assert.StartsWith(
            "ComplexNavigationsQueryTestBase`1",
            dataDeclaration.DeclaringType!.Name,
            StringComparison.Ordinal);

        Assert.NotEmpty(dataDeclaration.GetCustomAttributes<DataAttribute>(inherit: false));
    }

    /// <summary>
    /// Guards against the silent-pass mechanisms that previously allowed an inherited
    /// specification assertion to be reported as successful without executing.
    /// </summary>
    [Fact]
    public void Specification_sources_contain_no_silent_pass_mechanisms()
    {
        // Arrange
        var specificationDirectory = Path.Combine(
            FindRepositoryRoot(),
            "tests",
            "Doka.EntityFrameworkCore.MySql.Functional.Tests",
            "Specification");

        var forbiddenFragments = new[]
        {
            "DOKA_SPEC_TEST_PROBE_" + "EXEMPTIONS", "Skip" + "Exception", "Task." + "CompletedTask",
        };

        // Act
        var violations = Directory
            .EnumerateFiles(specificationDirectory, "*.cs", SearchOption.AllDirectories)
            .SelectMany(sourcePath =>
            {
                var source = File.ReadAllText(sourcePath);

                return forbiddenFragments
                    .Where(fragment => source.Contains(fragment, StringComparison.Ordinal))
                    .Select(fragment => $"{sourcePath}: {fragment}");
            })
            .ToList();

        // Assert
        Assert.Empty(violations);
    }

    private static JsonDocument LoadLedger()
    {
        var path = Path.Combine(
            AppContext.BaseDirectory,
            "Specification",
            "SpecDispositions.json");

        Assert.True(File.Exists(path), $"Specification disposition ledger not found at '{path}'.");
        return JsonDocument.Parse(File.ReadAllText(path));
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent)
        {
            if (File.Exists(
                Path.Combine(
                    directory.FullName,
                    "Doka.EntityFrameworkCore.MySql.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            "Could not locate the repository root from the functional-test output path.");
    }
}
