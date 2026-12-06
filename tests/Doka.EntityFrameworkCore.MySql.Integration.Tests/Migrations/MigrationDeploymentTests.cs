namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Deploys the migrations of the MigrationsWorkflow sample the ways a user does: through the application, the EF
/// Core tools, the generated SQL scripts in the server's own client, and a migration bundle.
/// </summary>
/// <remarks>
/// WHY: The class runs alone. Its cases start the EF Core tools, which evaluate the sample project, and one case
/// compares the state of the source tree before and after a bundle build.
/// </remarks>
[IntegrationDatabaseTest]
[Collection(ProcessWideIntegrationTestGroup.Name)]
public sealed partial class MigrationDeploymentTests : IClassFixture<MigrationDeploymentArtifacts>
{
    private static readonly string[] s_applicationCommands = ["migrate", "migrate-direct"];

    private static readonly string[] s_handlerScopeMarkers =
    [
        "CREATE TEMPORARY TABLE `MigrationWorkflowHandlerScope`",
        "INSERT INTO `MigrationWorkflowHandlerScope`",
        "CREATE TABLE `MigrationWorkflowHandlerEvidence`",
        "DELETE FROM `MigrationWorkflowHandlerScope`",
        "DROP TEMPORARY TABLE IF EXISTS `MigrationWorkflowHandlerScope`",
    ];

    private static readonly string[] s_temporalDefaults =
    [
        "DEFAULT (DATE '2026-08-17')",
        "DEFAULT (TIME '12:34:56.123456')",
        "DEFAULT (DATE '2028-02-03')",
        "DEFAULT (TIME '04:05:06.654321')",
    ];

    private readonly MigrationDeploymentArtifacts _artifacts;

    /// <summary>Receives the scripts and the bundle the cases of this class share.</summary>
    /// <param name="artifacts">The generated deployment artifacts.</param>
    public MigrationDeploymentTests(
        MigrationDeploymentArtifacts artifacts
    )
    {
        _artifacts = artifacts;
    }

    /// <summary>Supplies only the supported engines selected for this test run.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSupportedTargets()
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .Select(static target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies that the sample model has no change its checked-in migrations lack.</summary>
    [Fact]
    public async Task Sample_model_matches_its_checked_in_snapshot()
    {
        // Act
        var result = await MigrationDeploymentArtifacts.RunEfAsync(
            ["migrations", "has-pending-model-changes"],
            serverVersion: null,
            CancellationToken.None);

        // Assert
        Assert.True(result.ExitCode == 0, result.Output);
    }

    /// <summary>
    /// Verifies that both generated scripts run the handler scope around its body and write temporal defaults as
    /// parenthesized expressions.
    /// </summary>
    /// <param name="targetName">The engine the scripts are generated for.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public async Task Generated_scripts_scope_the_handler_and_parenthesize_temporal_defaults(
        string targetName
    )
    {
        // Arrange
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        // Act
        var scripts = await _artifacts.GetScriptsAsync(target, CancellationToken.None);

        // Assert
        Assert.All([scripts.Normal, scripts.Idempotent], AssertGeneratedScript);
    }

    /// <summary>Verifies that the server's client stops a script at a failed statement.</summary>
    /// <param name="targetName">The engine whose client runs the script.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public async Task Script_client_stops_at_a_failed_statement(
        string targetName
    )
    {
        // Arrange
        const string markerTable = "DokaFailedScopedScriptContinuation";
        await using var deployment = await Deployment.CreateAsync(targetName, CancellationToken.None);
        var script = $"""
            CREATE TEMPORARY TABLE `DokaFailedScopedScriptSession` (`Id` int NOT NULL);
            SIGNAL SQLSTATE '45000' SET MYSQL_ERRNO = 1644, MESSAGE_TEXT = 'expected scoped script failure';
            CREATE TABLE `{markerTable}` (`Id` int NOT NULL);
            """;

        // Act
        var result = await deployment.RunClientAsync(script, CancellationToken.None);

        // Assert
        Assert.NotEqual(0, result.ExitCode);
        Assert.Equal(0L, await deployment.CountTablesAsync(markerTable, CancellationToken.None));
    }

    /// <summary>Verifies that the application applies, reapplies and leaves a state the tools roll back.</summary>
    /// <param name="targetName">The engine the migrations are deployed to.</param>
    /// <param name="command">The application command that applies the migrations.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(ApplicationCases))]
    public async Task Application_applies_reapplies_and_rolls_back(
        string targetName,
        string command
    )
    {
        // Arrange
        await using var deployment = await Deployment.CreateAsync(targetName, CancellationToken.None);

        // Act
        // WHY: The steps depend on each other: the second application must find the state of the first, and the
        // rollback must find the applied migrations.
        await deployment.RunWorkflowAsync(command, CancellationToken.None);
        await deployment.RunWorkflowAsync(command, CancellationToken.None);
        await deployment.RunWorkflowAsync("verify-latest", CancellationToken.None);
        await deployment.RunEfUpdateAsync("0", CancellationToken.None);

        // Assert
        await deployment.RunWorkflowAsync("verify-rolled-back", CancellationToken.None);
    }

    /// <summary>Supplies both application commands for every selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string, string>> ApplicationCases() => IntegrationTestEnvironment
        .GetSupportedTargets()
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .SelectMany(static target => s_applicationCommands.Select(command =>
            new TheoryDataRow<string, string>(target.ToString(), command)));

    /// <summary>Verifies that <c>dotnet ef database update</c> applies, reapplies and rolls back.</summary>
    /// <param name="targetName">The engine the migrations are deployed to.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public async Task Ef_database_update_applies_reapplies_and_rolls_back(
        string targetName
    )
    {
        // Arrange
        await using var deployment = await Deployment.CreateAsync(targetName, CancellationToken.None);

        // Act
        // WHY: The steps depend on each other, as in the application lifecycle.
        await deployment.RunEfUpdateAsync(null, CancellationToken.None);
        await deployment.RunEfUpdateAsync(null, CancellationToken.None);
        await deployment.RunWorkflowAsync("verify-latest", CancellationToken.None);
        await deployment.RunEfUpdateAsync("0", CancellationToken.None);

        // Assert
        await deployment.RunWorkflowAsync("verify-rolled-back", CancellationToken.None);
    }

    /// <summary>Verifies that the generated script deploys the latest schema through the server's client.</summary>
    /// <param name="targetName">The engine the script is deployed to.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public async Task Generated_script_deploys_the_latest_schema(
        string targetName
    )
    {
        // Arrange
        await using var deployment = await Deployment.CreateAsync(targetName, CancellationToken.None);
        var scripts = await _artifacts.GetScriptsAsync(deployment.Target, CancellationToken.None);
        var script = await File.ReadAllTextAsync(scripts.Normal, CancellationToken.None);

        // Act
        var result = await deployment.RunClientAsync(script, CancellationToken.None);

        // Assert
        Assert.True(result.ExitCode == 0, result.Output);
        await deployment.RunWorkflowAsync("verify-latest", CancellationToken.None);
    }

    /// <summary>Verifies that the idempotent script can run twice and leaves the latest schema both times.</summary>
    /// <param name="targetName">The engine the script is deployed to.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public async Task Idempotent_script_deploys_the_latest_schema_twice(
        string targetName
    )
    {
        // Arrange
        await using var deployment = await Deployment.CreateAsync(targetName, CancellationToken.None);
        var scripts = await _artifacts.GetScriptsAsync(deployment.Target, CancellationToken.None);
        var script = await File.ReadAllTextAsync(scripts.Idempotent, CancellationToken.None);

        // Act
        // WHY: The second run must find the schema the first run created.
        var first = await deployment.RunClientAsync(script, CancellationToken.None);
        await deployment.RunWorkflowAsync("verify-latest", CancellationToken.None);
        var second = await deployment.RunClientAsync(script, CancellationToken.None);

        // Assert
        Assert.True(first.ExitCode == 0, first.Output);
        Assert.True(second.ExitCode == 0, second.Output);
        await deployment.RunWorkflowAsync("verify-latest", CancellationToken.None);
    }

    /// <summary>Verifies that the migration bundle applies, reapplies, rolls back to zero and recovers.</summary>
    /// <param name="targetName">The engine the bundle is deployed to.</param>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public async Task Bundle_applies_reapplies_rolls_back_and_recovers(
        string targetName
    )
    {
        // Arrange
        await using var deployment = await Deployment.CreateAsync(targetName, CancellationToken.None);
        var bundle = await _artifacts.GetBundleAsync(CancellationToken.None);

        // Act
        // WHY: Each step consumes the database state the step before it left.
        await deployment.RunBundleAsync(bundle, null, CancellationToken.None);
        await deployment.RunBundleAsync(bundle, null, CancellationToken.None);
        await deployment.RunWorkflowAsync("verify-latest", CancellationToken.None);
        await deployment.RunBundleAsync(bundle, "0", CancellationToken.None);
        await deployment.RunWorkflowAsync("verify-rolled-back", CancellationToken.None);
        await deployment.RunBundleAsync(bundle, null, CancellationToken.None);

        // Assert
        await deployment.RunWorkflowAsync("verify-latest", CancellationToken.None);
    }

    private static void AssertGeneratedScript(
        string scriptPath
    )
    {
        var script = File.ReadAllText(scriptPath);
        var positions = s_handlerScopeMarkers
            .Select(marker => script.IndexOf(marker, StringComparison.Ordinal))
            .ToArray();

        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);

        Assert.All(s_temporalDefaults, expected => Assert.Contains(expected, script, StringComparison.Ordinal));

        Assert.DoesNotMatch(UnparenthesizedTemporalDefault(), script);
    }

    [GeneratedRegex(@"DEFAULT\s+(DATE|TIME)\s+'", RegexOptions.CultureInvariant)]
    private static partial Regex UnparenthesizedTemporalDefault();
}
