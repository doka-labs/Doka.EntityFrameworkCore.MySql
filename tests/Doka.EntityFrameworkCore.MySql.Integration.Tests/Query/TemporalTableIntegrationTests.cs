namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies the temporal-table contract against every supported live engine.
/// </summary>
[IntegrationDatabaseTest]
public sealed partial class TemporalTableIntegrationTests
{
    private const string TableName = "IntTemporalItems";
    private const string HistoryTableName = "IntTemporalItemsHistory";
    private const string PeriodStartColumnName = "ValidFrom";

    private const string PeriodEndColumnName = "ValidTo";

    // WHY: The history schema is part of this test's fixed model and source
    // assertions. No other parallel class uses the container's base database.
    private const string TestDatabaseName = "doka_provider";

    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>
    /// Returns each selected engine with a table created as temporal and with a table that became
    /// temporal through a later migration.
    /// </summary>
    public static IEnumerable<TheoryDataRow<string, bool>> TemporalTableCases
        => SelectedSupportedTargets.SelectMany(target => new[]
        {
            new TheoryDataRow<string, bool>(target.Data, false), new TheoryDataRow<string, bool>(target.Data, true),
        });

    /// <summary>Verifies a temporal table has the physical shape of its engine.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(TemporalTableCases))]
    public Task Temporal_table_has_the_physical_shape_of_its_engine(
        string targetName,
        bool enabledByLaterMigration
    ) => WithSchemaAsync(
        targetName,
        GetTemporalState(enabledByLaterMigration),
        VerifyTemporalShapeAsync,
        CancellationToken.None);

    /// <summary>Verifies temporal queries return each version for its period.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(TemporalTableCases))]
    public Task Temporal_queries_return_each_version_for_its_period(
        string targetName,
        bool enabledByLaterMigration
    ) => WithSchemaAsync(
        targetName,
        GetTemporalState(enabledByLaterMigration),
        VerifyTemporalQueriesAsync,
        CancellationToken.None);

    /// <summary>Verifies a temporal query forwards the caller's cancellation token to the command.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(TemporalTableCases))]
    public Task Temporal_query_forwards_the_cancellation_token(
        string targetName,
        bool enabledByLaterMigration
    ) => WithSchemaAsync(
        targetName,
        GetTemporalState(enabledByLaterMigration),
        VerifyCancellationContractAsync,
        CancellationToken.None);

    /// <summary>Verifies the database model factory reads the temporal table annotations.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Database_model_reads_the_temporal_annotations(
        string targetName
    ) => WithSchemaAsync(targetName, SchemaState.Temporal, VerifyDatabaseModelAsync, CancellationToken.None);

    /// <summary>Verifies the scaffolded context declares the temporal table.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Scaffolded_context_declares_the_temporal_table(
        string targetName
    ) => WithSchemaAsync(targetName, SchemaState.Temporal, VerifyScaffoldedContextAsync, CancellationToken.None);

    /// <summary>Verifies dropping a temporal table removes the table, its history and its triggers.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Dropping_the_temporal_table_removes_table_history_and_triggers(
        string targetName
    ) => WithSchemaAsync(targetName, SchemaState.Temporal, VerifyTemporalDropAsync, CancellationToken.None);

    /// <summary>Verifies rolled-back writes leave neither current nor history rows.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Rolled_back_writes_leave_no_current_or_history_rows(
        string targetName
    ) => WithSchemaAsync(targetName, SchemaState.Temporal, VerifyRollbackAsync, CancellationToken.None);

    /// <summary>Verifies a stale update is rejected and the history keeps only committed versions.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Stale_update_is_rejected_and_history_keeps_only_committed_versions(
        string targetName
    ) => WithSchemaAsync(targetName, SchemaState.Temporal, VerifyConcurrencyConflictAsync, CancellationToken.None);

    /// <summary>Verifies a table mapped without versioning has no temporal objects.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Non_temporal_table_has_no_temporal_objects(
        string targetName
    ) => WithSchemaAsync(targetName, SchemaState.NonTemporal, VerifyNonTemporalShapeAsync, CancellationToken.None);

    /// <summary>Verifies disabling versioning restores the non-temporal shape.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Disabling_versioning_restores_the_non_temporal_shape(
        string targetName
    ) => WithSchemaAsync(
        targetName,
        SchemaState.TemporalAfterTransition,
        VerifyDisablingVersioningAsync,
        CancellationToken.None);

    /// <summary>Verifies a table whose versioning was disabled drops without leftover objects.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Dropping_the_table_after_disabling_versioning_removes_every_object(
        string targetName
    ) => WithSchemaAsync(
        targetName,
        SchemaState.NonTemporalAfterTransition,
        VerifyNonTemporalDropAsync,
        CancellationToken.None);

    /// <summary>Verifies the temporal migrations leave the caller's session state unchanged.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Temporal_migrations_preserve_the_caller_session_state(
        string targetName
    ) => WithSchemaAsync(targetName, SchemaState.Empty, VerifySessionStateAsync, CancellationToken.None);

    private static SchemaState GetTemporalState(
        bool enabledByLaterMigration
    ) => enabledByLaterMigration
        ? SchemaState.TemporalAfterTransition
        : SchemaState.Temporal;
}
