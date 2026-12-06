namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies the spatial contracts that differ by driver shape or engine version
/// against live supported servers.
/// </summary>
[IntegrationDatabaseTest]
public sealed partial class MySqlNetTopologySuiteContractIntegrationTests
    : IClassFixture<MySqlNetTopologySuiteContractIntegrationTests.SpatialFixture>
{
    private const string MaterializationTable = "DokaSpatialMaterialization";
    private const string MaterializationChildTable = "DokaSpatialMaterializationChild";
    private const string CrossesTable = "DokaSpatialCrosses";
    private const string SridTable = "DokaSpatialSrid";

    private static readonly IntegrationDatabaseTarget[] s_materializationTargets =
        [IntegrationDatabaseTarget.MySql84, IntegrationDatabaseTarget.MariaDb118];

    private static readonly IntegrationDatabaseTarget[] s_mariaDbTargets =
    [
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ];

    private static readonly IntegrationDatabaseTarget[] s_functionTargets =
        [IntegrationDatabaseTarget.MySql84, IntegrationDatabaseTarget.MySql97, IntegrationDatabaseTarget.MariaDb123];

    private static readonly string[] s_materializationShapes = ["Untracked", "Scalar", "Include", "SplitInclude"];
    private static readonly string[] s_geometryFunctions = ["Buffer", "Combine", "Union", "Envelope"];

    private readonly SpatialFixture _fixture;

    /// <summary>Uses lazily seeded, class-owned spatial datasets.</summary>
    public MySqlNetTopologySuiteContractIntegrationTests(
        SpatialFixture fixture
    )
    {
        _fixture = fixture;
    }

    /// <summary>Identifies MariaDB versions that enforce SRID through a check constraint.</summary>
    public static IEnumerable<object[]> MariaDbCases => s_mariaDbTargets
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .Select(target => new object[] { target.ToString() });

    /// <summary>Identifies engines that exercise every geometry reader shape.</summary>
    public static IEnumerable<object[]> MaterializationTargetCases => s_materializationTargets
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .Select(target => new object[] { target.ToString() });

    /// <summary>Identifies the independent untracked/projection/include reader paths.</summary>
    public static IEnumerable<object[]> MaterializationCases
        => from target in s_materializationTargets.Where(IntegrationTestEnvironment.IsTargetSelected)
            from shape in s_materializationShapes
            select new object[] { target.ToString(), shape };

    /// <summary>Identifies engines that expose the tested scalar and aggregate functions.</summary>
    public static IEnumerable<object[]> FunctionTargetCases => s_functionTargets
        .Where(IntegrationTestEnvironment.IsTargetSelected)
        .Select(target => new object[] { target.ToString() });

    /// <summary>Identifies each independently executable geometry-returning function.</summary>
    public static IEnumerable<object[]> GeometryFunctionCases
        => from target in s_functionTargets.Where(IntegrationTestEnvironment.IsTargetSelected)
            from function in s_geometryFunctions
            select new object[] { target.ToString(), function };

    /// <summary>Verifies the scalar validity function independently of geometry-returning functions.</summary>
    [RequiresDatabaseTargetsTheory(
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb123)]
    [MemberData(nameof(FunctionTargetCases))]
    public async Task Supported_validity_function_executes(
        string target
    )
    {
        // Arrange
        await using var context = await _fixture.CreateFunctionContextAsync(
            Enum.Parse<IntegrationDatabaseTarget>(target),
            CancellationToken.None);

        var query = context.Rows.Select(row => row.LeftGeometry!.IsValid);

        // Act
        var actual = await query
            .SingleAsync()
            .ConfigureAwait(false);

        // Assert
        Assert.True(actual);
    }
}
