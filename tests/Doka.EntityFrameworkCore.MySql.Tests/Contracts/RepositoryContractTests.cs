namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>Verifies repository contracts fail precisely at their public engineering boundaries.</summary>
public sealed class RepositoryContractTests
{
    /// <summary>
    /// Verifies repository contract passes.
    /// </summary>
    [Fact]
    public void Repository_contract_passes()
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();

        // Act
        var report = RepositoryContractValidator.Validate(repositoryRoot);

        // Assert
        Assert.True(report.IsValid, string.Join(Environment.NewLine, report.Errors));
        Assert.Equal(18, report.ExampleCount);
        Assert.True(report.MarkdownDocumentCount > 0);
        Assert.True(report.LocalLinkCount > 0);
    }

    /// <summary>Each application text default remains independently required by the runnable scenario contract.</summary>
    /// <param name="missingToken">The one default-setting call removed from the otherwise unchanged example.</param>
    [Theory]
    [InlineData("DefaultCharSet")]
    [InlineData("DefaultCollation")]
    public void Text_default_example_contract_rejects_a_missing_default_option(
        string missingToken
    )
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();
        using var directory = new TemporaryDirectory();
        var relativeExample = "samples/CharSetAndCollation";
        var exampleDirectory = Path.Combine(directory.Path, relativeExample);
        Directory.CreateDirectory(exampleDirectory);

        foreach (var file in new[] { "CharSetAndCollation.csproj", "README.md", "Program.cs" })
        {
            File.Copy(Path.Combine(repositoryRoot, relativeExample, file), Path.Combine(exampleDirectory, file));
        }

        var sourcePath = Path.Combine(exampleDirectory, "Program.cs");
        var source = File.ReadAllText(sourcePath);
        File.WriteAllText(sourcePath, source.Replace(missingToken, "RemovedTextOption", StringComparison.Ordinal));

        // Act
        var report = ExampleContractValidator.Validate(directory.Path);

        // Assert
        // WHY: This minimal fixture owns one scenario; other absent examples have distinct paths and cannot satisfy its exact error oracle.
        var error = Assert.Single(report.Errors, error => error.RelativePath == relativeExample);
        Assert.Equal($"Required scenario token is missing: {missingToken}.", error.Message);
    }

    /// <summary>
    /// Verifies documentation links reject a missing file or anchor independently.
    /// </summary>
    [Theory]
    [InlineData("docs/missing.md", "Target file does not exist")]
    [InlineData("docs/guide.md#missing", "Anchor '#missing' does not exist")]
    public void Documentation_contract_rejects_missing_targets(
        string target,
        string expectedError
    )
    {
        // Arrange
        using var directory = new TemporaryDirectory();
        var docs = Path.Combine(directory.Path, "docs");
        Directory.CreateDirectory(docs);
        File.WriteAllText(Path.Combine(docs, "guide.md"), "# Guide\n");
        File.WriteAllText(
            Path.Combine(directory.Path, "README.md"),
            $"# Project\n\n[Missing]({target})\n");

        // Act
        var report = DocumentationContract.ValidateLocalLinks(directory.Path);

        // Assert
        Assert.Equal(1, report.LinkCount);
        Assert.Contains(
            expectedError,
            Assert.Single(report.Errors)
                .Message,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that a package README accepts absolute links and in-document anchors and rejects a relative
    /// link, which nuget.org cannot resolve.
    /// </summary>
    /// <param name="target">The link target of the package README.</param>
    /// <param name="accepted">Whether the contract accepts the target.</param>
    [Theory]
    [InlineData("https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql/blob/main/README.md", true)]
    [InlineData("#usage", true)]
    [InlineData("../../README.md", false)]
    [InlineData("../../docs/guides/migrations.md#deploy", false)]
    public void Documentation_contract_accepts_only_absolute_links_in_package_readmes(
        string target,
        bool accepted
    )
    {
        // Arrange
        using var directory = new TemporaryDirectory();
        var package = Path.Combine(directory.Path, "src", "Package");
        Directory.CreateDirectory(package);
        Directory.CreateDirectory(Path.Combine(directory.Path, "src", "WithoutReadme"));
        File.WriteAllText(
            Path.Combine(package, "README.md"),
            $"# Package\n\n## Usage\n\n[Link]({target})\n");

        // Act
        var errors = DocumentationContract
            .ValidatePackageReadme(directory.Path)
            .ToArray();

        // Assert
        if (accepted)
        {
            Assert.Empty(errors);
        }
        else
        {
            var error = Assert.Single(errors);
            Assert.Equal("src/Package/README.md", error.RelativePath);
            Assert.Contains("must be absolute", error.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>Verifies illustrative links inside fenced code do not become documentation dependencies.</summary>
    [Fact]
    public void Documentation_contract_ignores_fenced_examples()
    {
        // Arrange
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            Path.Combine(directory.Path, "README.md"),
            "# Project\n\n```markdown\n[Illustrative](ignored.md)\n```\n");

        // Act
        var report = DocumentationContract.ValidateLocalLinks(directory.Path);

        // Assert
        Assert.Equal(0, report.LinkCount);
        Assert.Empty(report.Errors);
    }

    /// <summary>
    /// Verifies that the image pin contract accepts workflows without an image reference and rejects a workflow
    /// that holds one, whether it equals the Compose pin or not.
    /// </summary>
    /// <param name="copy">The copy the workflow receives; null leaves the workflow unchanged.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("same")]
    [InlineData("other")]
    public void Image_pin_contract_accepts_only_workflows_without_an_image_reference(
        string? copy
    )
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();
        using var directory = new TemporaryDirectory();
        foreach (var relativePath in new[]
            {
                "docker/compose.yml",
                ".github/workflows/ci.yml",
                "tests/Doka.EntityFrameworkCore.MySql.TestUtilities/TestDatabaseImages.cs",
            })
        {
            var destination = Path.Combine(directory.Path, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(Path.Combine(repositoryRoot, relativePath), destination);
        }

        var compose = File.ReadAllText(Path.Combine(directory.Path, "docker/compose.yml"));
        var pin = Regex.Match(compose, "mysql:8\\.4[^\\s]+@sha256:[0-9a-f]{64}", RegexOptions.CultureInvariant)
            .Value;

        var reference = copy switch
        {
            "same" => pin,
            "other" => pin[..^1]
                + (pin[^1] == '0'
                    ? '1'
                    : '0'),
            _ => null,
        };

        if (reference is not null)
        {
            File.AppendAllText(
                Path.Combine(directory.Path, ".github/workflows/ci.yml"),
                $"\n# Declared image: {reference}\n");
        }

        // Act
        var errors = ImagePinContract.Validate(directory.Path);

        // Assert
        if (reference is null)
        {
            Assert.Empty(errors);
        }
        else
        {
            var error = Assert.Single(errors);
            Assert.Equal(".github/workflows/ci.yml", error.RelativePath);
            Assert.Contains(reference, error.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Verifies commit message gate accepts the contract and rejects an invalid subject.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Commit_message_gate_accepts_only_the_repository_contract(
        bool valid
    )
    {
        // Arrange
        var repositoryRoot = FindRepositoryRoot();
        using var directory = new TemporaryDirectory();
        var messagePath = Path.Combine(directory.Path, "COMMIT_EDITMSG");
        File.WriteAllText(
            messagePath,
            valid
                ? "fix(provider): preserve exact tree trust\n\n"
                + "- Main qualification must reuse only identical PR content.\n\n"
                + "- Bind the merged commit to its qualified PR tree.\n"
                + "- Reject missing, ambiguous, or changed tree evidence.\n"
                : "invalid subject\n");

        // Act
        var (exitCode, standardError) = RunCommitMessageGate(repositoryRoot, messagePath);

        // Assert
        Assert.Equal(
            valid
                ? 0
                : 1,
            exitCode);

        if (!valid)
        {
            Assert.Contains("Commit message rejected", standardError, StringComparison.Ordinal);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Doka.EntityFrameworkCore.MySql.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root not found.");
    }

    private static (int ExitCode, string StandardError) RunCommitMessageGate(
        string repositoryRoot,
        string messagePath
    )
    {
        var startInfo = new ProcessStartInfo("bash")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };

        startInfo.ArgumentList.Add(Path.Combine(repositoryRoot, "eng/quality/commit-message.sh"));
        startInfo.ArgumentList.Add(messagePath);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Commit message gate did not start.");

        process.WaitForExit();

        return (process.ExitCode, process.StandardError.ReadToEnd());
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"doka-repository-contract-{Guid.NewGuid():N}");
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
