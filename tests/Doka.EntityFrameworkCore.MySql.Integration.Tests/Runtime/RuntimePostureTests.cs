namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Runs the smoke applications of the provider and of the cache untrimmed, fully trimmed and, for the cache,
/// compiled ahead of time against MySQL 8.4.
/// </summary>
/// <remarks>
/// WHY: The class runs alone and on one engine. Its cases build and publish applications, and trimming does not
/// depend on the engine. The provider is not compiled ahead of time: EF Core's support for it is experimental
/// (D-017).
/// </remarks>
[IntegrationDatabaseTest]
[Collection(ProcessWideIntegrationTestGroup.Name)]
public sealed class RuntimePostureTests : IClassFixture<RuntimePostureBuild>
{
    private readonly RuntimePostureBuild _build;

    /// <summary>Receives the build tree the cases of this class share.</summary>
    /// <param name="build">The restored build tree.</param>
    public RuntimePostureTests(
        RuntimePostureBuild build
    )
    {
        _build = build;
    }

    /// <summary>Verifies that a smoke application runs from its project without trimming.</summary>
    /// <param name="application">The smoke application.</param>
    [RequiresDatabaseTargetsTheory([IntegrationDatabaseTarget.MySql84])]
    [InlineData(RuntimePostureBuild.ProviderSmoke)]
    [InlineData(RuntimePostureBuild.CacheSmoke)]
    public async Task Smoke_application_runs_untrimmed(
        string application
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetBaseConnectionString(IntegrationDatabaseTarget.MySql84);
        var sourceBefore = await RuntimePostureBuild.ReadSourceStatusAsync(CancellationToken.None);

        // Act
        var result = await _build.RunAsync(application, connectionString, CancellationToken.None);

        // Assert
        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal(sourceBefore, await RuntimePostureBuild.ReadSourceStatusAsync(CancellationToken.None));
    }

    /// <summary>Verifies that a published smoke application runs after trimming or ahead-of-time compilation.</summary>
    /// <param name="application">The smoke application.</param>
    /// <param name="nativeAot">Whether the application is compiled ahead of time instead of trimmed.</param>
    [RequiresDatabaseTargetsTheory([IntegrationDatabaseTarget.MySql84])]
    [InlineData(RuntimePostureBuild.ProviderSmoke, false)]
    [InlineData(RuntimePostureBuild.CacheSmoke, false)]
    [InlineData(RuntimePostureBuild.CacheSmoke, true)]
    public async Task Published_smoke_application_runs(
        string application,
        bool nativeAot
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetBaseConnectionString(IntegrationDatabaseTarget.MySql84);
        var sourceBefore = await RuntimePostureBuild.ReadSourceStatusAsync(CancellationToken.None);

        // Act
        var result = await _build.PublishAndRunAsync(application, nativeAot, connectionString, CancellationToken.None);

        // Assert
        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal(sourceBefore, await RuntimePostureBuild.ReadSourceStatusAsync(CancellationToken.None));
    }
}
