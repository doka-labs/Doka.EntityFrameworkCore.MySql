namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task First_named_mapping_keeps_navigation_on_mysql84() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MySql84,
        "First",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task First_named_mapping_keeps_navigation_on_mysql97() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MySql97,
        "First",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task First_named_mapping_keeps_navigation_on_mariadb1011() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        "First",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task First_named_mapping_keeps_navigation_on_mariadb114() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb114,
        "First",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task First_named_mapping_keeps_navigation_on_mariadb118() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb118,
        "First",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task First_named_mapping_keeps_navigation_on_mariadb123() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb123,
        "First",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Second_named_mapping_keeps_navigation_on_mysql84() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MySql84,
        "Second",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Second_named_mapping_keeps_navigation_on_mysql97() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MySql97,
        "Second",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Second_named_mapping_keeps_navigation_on_mariadb1011() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        "Second",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Second_named_mapping_keeps_navigation_on_mariadb114() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb114,
        "Second",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Second_named_mapping_keeps_navigation_on_mariadb118() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb118,
        "Second",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Second_named_mapping_keeps_navigation_on_mariadb123() => VerifyNamedNavigationLineageAsync(
        IntegrationDatabaseTarget.MariaDb123,
        "Second",
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Join_result_keeps_selected_named_mapping_on_mysql84() => VerifyJoinResultPreservesNamedLineageAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Join_result_keeps_selected_named_mapping_on_mysql97() => VerifyJoinResultPreservesNamedLineageAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Join_result_keeps_selected_named_mapping_on_mariadb1011() => VerifyJoinResultPreservesNamedLineageAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Join_result_keeps_selected_named_mapping_on_mariadb114() => VerifyJoinResultPreservesNamedLineageAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Join_result_keeps_selected_named_mapping_on_mariadb118() => VerifyJoinResultPreservesNamedLineageAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Join_result_keeps_selected_named_mapping_on_mariadb123() => VerifyJoinResultPreservesNamedLineageAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Owned_navigation_after_binding_keeps_values_on_mysql84() => VerifyOwnedNavigationAfterBindingAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Owned_navigation_after_binding_keeps_values_on_mysql97() => VerifyOwnedNavigationAfterBindingAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Owned_navigation_after_binding_keeps_values_on_mariadb1011() => VerifyOwnedNavigationAfterBindingAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Owned_navigation_after_binding_keeps_values_on_mariadb114() => VerifyOwnedNavigationAfterBindingAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Owned_navigation_after_binding_keeps_values_on_mariadb118() => VerifyOwnedNavigationAfterBindingAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Owned_navigation_after_binding_keeps_values_on_mariadb123() => VerifyOwnedNavigationAfterBindingAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Historical_navigation_after_binding_keeps_instant_on_mysql84()
        => VerifyTemporalNavigationAfterBindingAsync(IntegrationDatabaseTarget.MySql84, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Historical_navigation_after_binding_keeps_instant_on_mysql97()
        => VerifyTemporalNavigationAfterBindingAsync(IntegrationDatabaseTarget.MySql97, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Historical_navigation_after_binding_keeps_instant_on_mariadb1011()
        => VerifyTemporalNavigationAfterBindingAsync(IntegrationDatabaseTarget.MariaDb1011, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Historical_navigation_after_binding_keeps_instant_on_mariadb114()
        => VerifyTemporalNavigationAfterBindingAsync(IntegrationDatabaseTarget.MariaDb114, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Historical_navigation_after_binding_keeps_instant_on_mariadb118()
        => VerifyTemporalNavigationAfterBindingAsync(IntegrationDatabaseTarget.MariaDb118, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Historical_navigation_after_binding_keeps_instant_on_mariadb123()
        => VerifyTemporalNavigationAfterBindingAsync(IntegrationDatabaseTarget.MariaDb123, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Projected_historical_navigation_keeps_instant_on_mysql84()
        => VerifyProjectedTemporalNavigationAfterBindingAsync(
            IntegrationDatabaseTarget.MySql84,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Projected_historical_navigation_keeps_instant_on_mysql97()
        => VerifyProjectedTemporalNavigationAfterBindingAsync(
            IntegrationDatabaseTarget.MySql97,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Projected_historical_navigation_keeps_instant_on_mariadb1011()
        => VerifyProjectedTemporalNavigationAfterBindingAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Projected_historical_navigation_keeps_instant_on_mariadb114()
        => VerifyProjectedTemporalNavigationAfterBindingAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Projected_historical_navigation_keeps_instant_on_mariadb118()
        => VerifyProjectedTemporalNavigationAfterBindingAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Projected_historical_navigation_keeps_instant_on_mariadb123()
        => VerifyProjectedTemporalNavigationAfterBindingAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Matching_historical_bindings_preserve_concat_bag_on_mysql84()
        => VerifyMatchingTemporalBindingsCanConcatenateAsync(IntegrationDatabaseTarget.MySql84, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Matching_historical_bindings_preserve_concat_bag_on_mysql97()
        => VerifyMatchingTemporalBindingsCanConcatenateAsync(IntegrationDatabaseTarget.MySql97, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Matching_historical_bindings_preserve_concat_bag_on_mariadb1011()
        => VerifyMatchingTemporalBindingsCanConcatenateAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Matching_historical_bindings_preserve_concat_bag_on_mariadb114()
        => VerifyMatchingTemporalBindingsCanConcatenateAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Matching_historical_bindings_preserve_concat_bag_on_mariadb118()
        => VerifyMatchingTemporalBindingsCanConcatenateAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Matching_historical_bindings_preserve_concat_bag_on_mariadb123()
        => VerifyMatchingTemporalBindingsCanConcatenateAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Current_and_historical_bindings_reject_before_io_on_mysql84()
        => VerifyCurrentAndHistoricalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MySql84,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Current_and_historical_bindings_reject_before_io_on_mysql97()
        => VerifyCurrentAndHistoricalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MySql97,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Current_and_historical_bindings_reject_before_io_on_mariadb1011()
        => VerifyCurrentAndHistoricalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Current_and_historical_bindings_reject_before_io_on_mariadb114()
        => VerifyCurrentAndHistoricalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Current_and_historical_bindings_reject_before_io_on_mariadb118()
        => VerifyCurrentAndHistoricalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Current_and_historical_bindings_reject_before_io_on_mariadb123()
        => VerifyCurrentAndHistoricalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Different_historical_instants_reject_before_io_on_mysql84()
        => VerifyDifferentTemporalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MySql84,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Different_historical_instants_reject_before_io_on_mysql97()
        => VerifyDifferentTemporalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MySql97,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Different_historical_instants_reject_before_io_on_mariadb1011()
        => VerifyDifferentTemporalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Different_historical_instants_reject_before_io_on_mariadb114()
        => VerifyDifferentTemporalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Different_historical_instants_reject_before_io_on_mariadb118()
        => VerifyDifferentTemporalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Different_historical_instants_reject_before_io_on_mariadb123()
        => VerifyDifferentTemporalBindingsRejectBeforeIoAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Optional_separate_owned_reference_materializes_on_mysql84()
        => VerifyOptionalSeparateOwnedMaterializationAsync(IntegrationDatabaseTarget.MySql84, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Optional_separate_owned_reference_materializes_on_mysql97()
        => VerifyOptionalSeparateOwnedMaterializationAsync(IntegrationDatabaseTarget.MySql97, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Optional_separate_owned_reference_materializes_on_mariadb1011()
        => VerifyOptionalSeparateOwnedMaterializationAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Optional_separate_owned_reference_materializes_on_mariadb114()
        => VerifyOptionalSeparateOwnedMaterializationAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Optional_separate_owned_reference_materializes_on_mariadb118()
        => VerifyOptionalSeparateOwnedMaterializationAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Optional_separate_owned_reference_materializes_on_mariadb123()
        => VerifyOptionalSeparateOwnedMaterializationAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);
}
