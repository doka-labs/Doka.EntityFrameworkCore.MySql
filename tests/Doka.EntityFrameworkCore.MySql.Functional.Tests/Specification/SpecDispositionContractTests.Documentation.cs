namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification;

public partial class SpecDispositionContractTests
{
    /// <summary>
    /// Keeps the public external-limitations inventories synchronized with every
    /// active engine and EF Core disposition while excluding structural
    /// non-applicability.
    /// </summary>
    [Fact]
    public void External_limitations_document_matches_active_external_dispositions()
    {
        // Arrange
        using var ledger = LoadLedger();
        var documentationRoot = Path.Combine(FindRepositoryRoot(), "docs");

        // Act
        var documentationPaths = new[]
        {
            Path.Combine(documentationRoot, "limitations.md"),
            Path.Combine(documentationRoot, "limitations", "database-engines.md"),
            Path.Combine(documentationRoot, "limitations", "ef-core.md"),
        };

        // Assert
        Assert.All(
            documentationPaths,
            documentationPath => Assert.True(
                File.Exists(documentationPath),
                $"External limitations document not found at '{documentationPath}'."));

        var documentation = string.Join(Environment.NewLine, documentationPaths.Select(File.ReadAllText));

        var dispositions = ledger
            .RootElement
            .GetProperty("activeDispositions")
            .EnumerateArray()
            .ToArray();

        foreach (var disposition in dispositions.Where(item => RequiredString(item, "classification") is
            "engine-limitation" or "framework-limitation"))
        {
            var id = RequiredString(disposition, "id");
            AssertDocumentedLimitation(documentation, $"### `{id}`");
        }

        foreach (var disposition in dispositions.Where(item =>
            RequiredString(item, "classification") == "not-applicable"))
        {
            var id = RequiredString(disposition, "id");

            Assert.DoesNotContain($"`{id}`", documentation, StringComparison.Ordinal);
        }

        foreach (var heading in s_publicBoundaryHeadings)
        {
            AssertDocumentedLimitation(documentation, $"### {heading}");
        }
    }

    private static int CountOccurrences(
        string text,
        string value
    )
    {
        var count = 0;
        var startIndex = 0;

        while ((startIndex = text.IndexOf(value, startIndex, StringComparison.Ordinal)) >= 0)
        {
            count++;
            startIndex += value.Length;
        }

        return count;
    }

    private static void AssertDocumentedLimitation(
        string documentation,
        string heading
    )
    {
        Assert.Equal(1, CountOccurrences(documentation, heading));

        var section = GetMarkdownSection(documentation, heading);

        Assert.Contains("- **Primary source", section, StringComparison.Ordinal);
        Assert.Matches(
            new Regex(
                @"retrieved\s+20\d{2}-\d{2}-\d{2}",
                RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1)),
            section);
    }

    private static string GetMarkdownSection(
        string documentation,
        string heading
    )
    {
        var start = documentation.IndexOf(heading, StringComparison.Ordinal);

        Assert.True(start >= 0, $"Missing Markdown heading '{heading}'.");

        var nextLevelThree = documentation.IndexOf(
            "\n### ",
            start + heading.Length,
            StringComparison.Ordinal);

        var nextLevelTwo = documentation.IndexOf(
            "\n## ",
            start + heading.Length,
            StringComparison.Ordinal);

        var end = new[] { nextLevelThree, nextLevelTwo }
            .Where(index => index >= 0)
            .DefaultIfEmpty(documentation.Length)
            .Min();

        return documentation[start..end];
    }
}
