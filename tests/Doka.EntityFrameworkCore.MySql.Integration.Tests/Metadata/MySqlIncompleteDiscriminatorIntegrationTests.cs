namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies complete and incomplete TPH discriminator mappings against live servers.
/// </summary>
[IntegrationDatabaseTest]
public sealed partial class MySqlIncompleteDiscriminatorIntegrationTests
{
    private const string StringTableName = "IncompleteDiscriminatorEntities";
    private const string IntTableName = "IncompleteIntDiscriminatorEntities";
    private const string ConvertedTableName = "IncompleteConvertedDiscriminatorEntities";
    private const string KnownConvertedValue = "K'\\nown";

    /// <summary>
    /// Reports SQL generation, synchronous execution, and asynchronous execution
    /// independently for each selected supported engine.
    /// </summary>
    public static TheoryData<string, string> DiscriminatorCases => CreateDiscriminatorCases();

    /// <summary>An incomplete string mapping filters rows with an unknown discriminator.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(DiscriminatorCases))]
    public Task Incomplete_mapping_filters_unknown_discriminator_values(
        string targetName,
        string probe
    ) => VerifyIncompleteMappingAsync(
        Enum.Parse<IntegrationDatabaseTarget>(targetName),
        Enum.Parse<DiscriminatorProbe>(probe),
        CancellationToken.None);

    /// <summary>A complete string mapping rejects an unknown discriminator.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(DiscriminatorCases))]
    public Task Complete_mapping_rejects_unknown_discriminator_values(
        string targetName,
        string probe
    ) => VerifyCompleteMappingAsync(
        Enum.Parse<IntegrationDatabaseTarget>(targetName),
        Enum.Parse<DiscriminatorProbe>(probe),
        CancellationToken.None);

    /// <summary>An incomplete integer mapping filters rows with an unknown discriminator.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(DiscriminatorCases))]
    public Task Incomplete_mapping_filters_unknown_int_discriminator_values(
        string targetName,
        string probe
    ) => VerifyIncompleteIntMappingAsync(
        Enum.Parse<IntegrationDatabaseTarget>(targetName),
        Enum.Parse<DiscriminatorProbe>(probe),
        CancellationToken.None);

    /// <summary>A complete integer mapping rejects an unknown discriminator.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(DiscriminatorCases))]
    public Task Complete_mapping_rejects_unknown_int_discriminator_values(
        string targetName,
        string probe
    ) => VerifyCompleteIntMappingAsync(
        Enum.Parse<IntegrationDatabaseTarget>(targetName),
        Enum.Parse<DiscriminatorProbe>(probe),
        CancellationToken.None);

    /// <summary>An incomplete converted mapping filters rows with an unknown discriminator.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(DiscriminatorCases))]
    public Task Incomplete_mapping_filters_unknown_converted_discriminator_values(
        string targetName,
        string probe
    ) => VerifyIncompleteConvertedMappingAsync(
        Enum.Parse<IntegrationDatabaseTarget>(targetName),
        Enum.Parse<DiscriminatorProbe>(probe),
        CancellationToken.None);

    /// <summary>A complete converted mapping rejects an unknown discriminator.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(DiscriminatorCases))]
    public Task Complete_mapping_rejects_unknown_converted_discriminator_values(
        string targetName,
        string probe
    ) => VerifyCompleteConvertedMappingAsync(
        Enum.Parse<IntegrationDatabaseTarget>(targetName),
        Enum.Parse<DiscriminatorProbe>(probe),
        CancellationToken.None);

    private static TheoryData<string, string> CreateDiscriminatorCases()
    {
        var cases = new TheoryData<string, string>();

        // WHY: Public xUnit theory methods cannot expose the internal target enum.
        foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
        {
            if (target == IntegrationDatabaseTarget.MySql80)
            {
                continue;
            }

            cases.Add(target.ToString(), nameof(DiscriminatorProbe.Sql));
            cases.Add(target.ToString(), nameof(DiscriminatorProbe.Sync));
            cases.Add(target.ToString(), nameof(DiscriminatorProbe.Async));
        }

        return cases;
    }

    private static DbContextOptions<TContext> CreateOptions<TContext>(
        IntegrationDatabaseTarget target
    )
        where TContext : DbContext
    {
        var builder = IntegrationTestDbContextOptions.Create<TContext>();
        builder.UseMySql(
            IntegrationTestEnvironment.GetConnectionString(target),
            IntegrationTestEnvironment.GetServerVersion(target));

        return builder.Options;
    }

    private static void AssertUnknownDiscriminatorException(
        InvalidOperationException exception,
        string unknownValue
    )
    {
        Assert.Contains("discriminator", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(unknownValue, exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Drops table for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="context">The context used for the database operation.</param>
    /// <param name="tableName">The table name.</param>
    [SuppressMessage(
        "Security",
        "EF1002:Risk of vulnerability to SQL injection",
        Justification = "WHY: DDL identifiers cannot be parameters; only fixture-owned table names"
            + " reach this delimited identifier.")]
    private static async Task DropTableAsync(
        DbContext context,
        string tableName,
        CancellationToken cancellationToken
    ) => await context
        .Database
        .ExecuteSqlRawAsync(
            $"DROP TABLE IF EXISTS `{tableName.Replace("`", "``", StringComparison.Ordinal)}`;",
            cancellationToken)
        .ConfigureAwait(false);

    private enum DiscriminatorProbe
    {
        Sql,
        Sync,
        Async,
    }
}
