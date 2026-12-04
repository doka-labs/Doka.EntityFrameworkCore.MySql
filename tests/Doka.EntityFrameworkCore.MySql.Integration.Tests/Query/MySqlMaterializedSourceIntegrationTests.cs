namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies statement-local source values and ordinary EF execution against each supported engine.
/// </summary>
[IntegrationDatabaseTest]
public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Volatile_values_are_shared_on_mysql84() => VerifyVolatileValuesSharedAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Volatile_values_are_shared_on_mysql97() => VerifyVolatileValuesSharedAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Volatile_values_are_shared_on_mariadb1011() => VerifyVolatileValuesSharedAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Volatile_values_are_shared_on_mariadb114() => VerifyVolatileValuesSharedAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Volatile_values_are_shared_on_mariadb118() => VerifyVolatileValuesSharedAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Volatile_values_are_shared_on_mariadb123() => VerifyVolatileValuesSharedAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Disjoint_arms_share_random_page_on_mysql84() => VerifyDisjointArmsShareRandomPageAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Disjoint_arms_share_random_page_on_mysql97() => VerifyDisjointArmsShareRandomPageAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Disjoint_arms_share_random_page_on_mariadb1011() => VerifyDisjointArmsShareRandomPageAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Disjoint_arms_share_random_page_on_mariadb114() => VerifyDisjointArmsShareRandomPageAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Disjoint_arms_share_random_page_on_mariadb118() => VerifyDisjointArmsShareRandomPageAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Disjoint_arms_share_random_page_on_mariadb123() => VerifyDisjointArmsShareRandomPageAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Duplicate_occurrences_are_preserved_on_mysql84() => VerifyDuplicateOccurrencesAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Duplicate_occurrences_are_preserved_on_mysql97() => VerifyDuplicateOccurrencesAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Duplicate_occurrences_are_preserved_on_mariadb1011() => VerifyDuplicateOccurrencesAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Duplicate_occurrences_are_preserved_on_mariadb114() => VerifyDuplicateOccurrencesAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Duplicate_occurrences_are_preserved_on_mariadb118() => VerifyDuplicateOccurrencesAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Duplicate_occurrences_are_preserved_on_mariadb123() => VerifyDuplicateOccurrencesAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Reference_filters_are_independent_on_mysql84() => VerifyReferenceFiltersIndependentAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Reference_filters_are_independent_on_mysql97() => VerifyReferenceFiltersIndependentAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Reference_filters_are_independent_on_mariadb1011() => VerifyReferenceFiltersIndependentAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Reference_filters_are_independent_on_mariadb114() => VerifyReferenceFiltersIndependentAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Reference_filters_are_independent_on_mariadb118() => VerifyReferenceFiltersIndependentAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Reference_filters_are_independent_on_mariadb123() => VerifyReferenceFiltersIndependentAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Empty_source_has_empty_envelope_on_mysql84() => VerifyEmptyEnvelopeAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Empty_source_has_empty_envelope_on_mysql97() => VerifyEmptyEnvelopeAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Empty_source_has_empty_envelope_on_mariadb1011() => VerifyEmptyEnvelopeAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Empty_source_has_empty_envelope_on_mariadb114() => VerifyEmptyEnvelopeAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Empty_source_has_empty_envelope_on_mariadb118() => VerifyEmptyEnvelopeAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Empty_source_has_empty_envelope_on_mariadb123() => VerifyEmptyEnvelopeAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Independent_bindings_have_independent_values_on_mysql84() => VerifyIndependentBindingsAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Independent_bindings_have_independent_values_on_mysql97() => VerifyIndependentBindingsAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Independent_bindings_have_independent_values_on_mariadb1011() => VerifyIndependentBindingsAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Independent_bindings_have_independent_values_on_mariadb114() => VerifyIndependentBindingsAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Independent_bindings_have_independent_values_on_mariadb118() => VerifyIndependentBindingsAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Independent_bindings_have_independent_values_on_mariadb123() => VerifyIndependentBindingsAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Changed_parameters_are_not_reused_on_mysql84() => VerifyChangedParametersAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Changed_parameters_are_not_reused_on_mysql97() => VerifyChangedParametersAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Changed_parameters_are_not_reused_on_mariadb1011() => VerifyChangedParametersAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Changed_parameters_are_not_reused_on_mariadb114() => VerifyChangedParametersAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Changed_parameters_are_not_reused_on_mariadb118() => VerifyChangedParametersAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Changed_parameters_are_not_reused_on_mariadb123() => VerifyChangedParametersAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Repeated_enumeration_recomputes_values_on_mysql84() => VerifyRepeatedEnumerationAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Repeated_enumeration_recomputes_values_on_mysql97() => VerifyRepeatedEnumerationAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Repeated_enumeration_recomputes_values_on_mariadb1011() => VerifyRepeatedEnumerationAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Repeated_enumeration_recomputes_values_on_mariadb114() => VerifyRepeatedEnumerationAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Repeated_enumeration_recomputes_values_on_mariadb118() => VerifyRepeatedEnumerationAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Repeated_enumeration_recomputes_values_on_mariadb123() => VerifyRepeatedEnumerationAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Compiled_query_preserves_binding_on_mysql84() => VerifyCompiledQueryAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Compiled_query_preserves_binding_on_mysql97() => VerifyCompiledQueryAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Compiled_query_preserves_binding_on_mariadb1011() => VerifyCompiledQueryAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Compiled_query_preserves_binding_on_mariadb114() => VerifyCompiledQueryAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Compiled_query_preserves_binding_on_mariadb118() => VerifyCompiledQueryAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Compiled_query_preserves_binding_on_mariadb123() => VerifyCompiledQueryAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Native_guid_null_collation_and_converter_are_preserved_on_mysql84() => VerifyNativeValuesAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Native_guid_null_collation_and_converter_are_preserved_on_mysql97() => VerifyNativeValuesAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Native_guid_null_collation_and_converter_are_preserved_on_mariadb1011() => VerifyNativeValuesAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Native_guid_null_collation_and_converter_are_preserved_on_mariadb114() => VerifyNativeValuesAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Native_guid_null_collation_and_converter_are_preserved_on_mariadb118() => VerifyNativeValuesAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Native_guid_null_collation_and_converter_are_preserved_on_mariadb123() => VerifyNativeValuesAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Entity_results_keep_tracking_on_mysql84() => VerifyEntityTrackingAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Entity_results_keep_tracking_on_mysql97() => VerifyEntityTrackingAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Entity_results_keep_tracking_on_mariadb1011() => VerifyEntityTrackingAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Entity_results_keep_tracking_on_mariadb114() => VerifyEntityTrackingAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Entity_results_keep_tracking_on_mariadb118() => VerifyEntityTrackingAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Entity_results_keep_tracking_on_mariadb123() => VerifyEntityTrackingAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Collection_results_keep_identifiers_on_mysql84() => VerifyCollectionResultsAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Collection_results_keep_identifiers_on_mysql97() => VerifyCollectionResultsAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Collection_results_keep_identifiers_on_mariadb1011() => VerifyCollectionResultsAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Collection_results_keep_identifiers_on_mariadb114() => VerifyCollectionResultsAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Collection_results_keep_identifiers_on_mariadb118() => VerifyCollectionResultsAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Collection_results_keep_identifiers_on_mariadb123() => VerifyCollectionResultsAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Cancellation_reaches_one_command_on_mysql84() => VerifyCancellationAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Cancellation_reaches_one_command_on_mysql97() => VerifyCancellationAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Cancellation_reaches_one_command_on_mariadb1011() => VerifyCancellationAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Cancellation_reaches_one_command_on_mariadb114() => VerifyCancellationAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Cancellation_reaches_one_command_on_mariadb118() => VerifyCancellationAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Cancellation_reaches_one_command_on_mariadb123() => VerifyCancellationAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Construction_does_not_execute_on_mysql84() => VerifyConstructionAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Construction_does_not_execute_on_mysql97() => VerifyConstructionAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Construction_does_not_execute_on_mariadb1011() => VerifyConstructionAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Construction_does_not_execute_on_mariadb114() => VerifyConstructionAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Construction_does_not_execute_on_mariadb118() => VerifyConstructionAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Construction_does_not_execute_on_mariadb123() => VerifyConstructionAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Client_source_projection_is_rejected_before_io_on_mysql84() => VerifyClientProjectionRejectedAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Client_source_projection_is_rejected_before_io_on_mysql97() => VerifyClientProjectionRejectedAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Client_source_projection_is_rejected_before_io_on_mariadb1011() => VerifyClientProjectionRejectedAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Client_source_projection_is_rejected_before_io_on_mariadb114() => VerifyClientProjectionRejectedAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Client_source_projection_is_rejected_before_io_on_mariadb118() => VerifyClientProjectionRejectedAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Client_source_projection_is_rejected_before_io_on_mariadb123() => VerifyClientProjectionRejectedAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Deferred_collection_source_is_rejected_before_io_on_mysql84() => VerifyCollectionSourceRejectedAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Deferred_collection_source_is_rejected_before_io_on_mysql97() => VerifyCollectionSourceRejectedAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Deferred_collection_source_is_rejected_before_io_on_mariadb1011()
        => VerifyCollectionSourceRejectedAsync(IntegrationDatabaseTarget.MariaDb1011, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Deferred_collection_source_is_rejected_before_io_on_mariadb114() => VerifyCollectionSourceRejectedAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Deferred_collection_source_is_rejected_before_io_on_mariadb118() => VerifyCollectionSourceRejectedAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Deferred_collection_source_is_rejected_before_io_on_mariadb123() => VerifyCollectionSourceRejectedAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Foreign_context_is_rejected_before_io_on_mysql84() => VerifyForeignContextRejectedAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Foreign_context_is_rejected_before_io_on_mysql97() => VerifyForeignContextRejectedAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Foreign_context_is_rejected_before_io_on_mariadb1011() => VerifyForeignContextRejectedAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Foreign_context_is_rejected_before_io_on_mariadb114() => VerifyForeignContextRejectedAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Foreign_context_is_rejected_before_io_on_mariadb118() => VerifyForeignContextRejectedAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Foreign_context_is_rejected_before_io_on_mariadb123() => VerifyForeignContextRejectedAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Dependent_binding_preserves_outer_values_on_mysql84() => VerifyDependentBindingAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Dependent_binding_preserves_outer_values_on_mysql97() => VerifyDependentBindingAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Dependent_binding_preserves_outer_values_on_mariadb1011() => VerifyDependentBindingAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Dependent_binding_preserves_outer_values_on_mariadb114() => VerifyDependentBindingAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Dependent_binding_preserves_outer_values_on_mariadb118() => VerifyDependentBindingAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Dependent_binding_preserves_outer_values_on_mariadb123() => VerifyDependentBindingAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Distinct_global_filter_parameters_are_preserved_on_mysql84()
        => VerifyDistinctGlobalFilterParametersAsync(IntegrationDatabaseTarget.MySql84, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Distinct_global_filter_parameters_are_preserved_on_mysql97()
        => VerifyDistinctGlobalFilterParametersAsync(IntegrationDatabaseTarget.MySql97, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Distinct_global_filter_parameters_are_preserved_on_mariadb1011()
        => VerifyDistinctGlobalFilterParametersAsync(IntegrationDatabaseTarget.MariaDb1011, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Distinct_global_filter_parameters_are_preserved_on_mariadb114()
        => VerifyDistinctGlobalFilterParametersAsync(IntegrationDatabaseTarget.MariaDb114, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Distinct_global_filter_parameters_are_preserved_on_mariadb118()
        => VerifyDistinctGlobalFilterParametersAsync(IntegrationDatabaseTarget.MariaDb118, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Distinct_global_filter_parameters_are_preserved_on_mariadb123()
        => VerifyDistinctGlobalFilterParametersAsync(IntegrationDatabaseTarget.MariaDb123, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Cached_global_filters_read_current_context_values_on_mysql84()
        => VerifyCachedGlobalFiltersUseCurrentContextValuesAsync(
            IntegrationDatabaseTarget.MySql84,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Cached_global_filters_read_current_context_values_on_mysql97()
        => VerifyCachedGlobalFiltersUseCurrentContextValuesAsync(
            IntegrationDatabaseTarget.MySql97,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Cached_global_filters_read_current_context_values_on_mariadb1011()
        => VerifyCachedGlobalFiltersUseCurrentContextValuesAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Cached_global_filters_read_current_context_values_on_mariadb114()
        => VerifyCachedGlobalFiltersUseCurrentContextValuesAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Cached_global_filters_read_current_context_values_on_mariadb118()
        => VerifyCachedGlobalFiltersUseCurrentContextValuesAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Cached_global_filters_read_current_context_values_on_mariadb123()
        => VerifyCachedGlobalFiltersUseCurrentContextValuesAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Paged_global_filter_is_not_reapplied_on_mysql84() => VerifyPagedGlobalFilterAppliedOnlyToSourceAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Paged_global_filter_is_not_reapplied_on_mysql97() => VerifyPagedGlobalFilterAppliedOnlyToSourceAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Paged_global_filter_is_not_reapplied_on_mariadb1011()
        => VerifyPagedGlobalFilterAppliedOnlyToSourceAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Paged_global_filter_is_not_reapplied_on_mariadb114() => VerifyPagedGlobalFilterAppliedOnlyToSourceAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Paged_global_filter_is_not_reapplied_on_mariadb118() => VerifyPagedGlobalFilterAppliedOnlyToSourceAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Paged_global_filter_is_not_reapplied_on_mariadb123() => VerifyPagedGlobalFilterAppliedOnlyToSourceAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Source_ignore_filters_keeps_query_wide_semantics_on_mysql84()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MySql84,
            true,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Source_ignore_filters_keeps_query_wide_semantics_on_mysql97()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MySql97,
            true,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Source_ignore_filters_keeps_query_wide_semantics_on_mariadb1011()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            true,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Source_ignore_filters_keeps_query_wide_semantics_on_mariadb114()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb114,
            true,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Source_ignore_filters_keeps_query_wide_semantics_on_mariadb118()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb118,
            true,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Source_ignore_filters_keeps_query_wide_semantics_on_mariadb123()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb123,
            true,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Outer_ignore_filters_keeps_query_wide_semantics_on_mysql84()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MySql84,
            false,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Outer_ignore_filters_keeps_query_wide_semantics_on_mysql97()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MySql97,
            false,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Outer_ignore_filters_keeps_query_wide_semantics_on_mariadb1011()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            false,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Outer_ignore_filters_keeps_query_wide_semantics_on_mariadb114()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb114,
            false,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Outer_ignore_filters_keeps_query_wide_semantics_on_mariadb118()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb118,
            false,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Outer_ignore_filters_keeps_query_wide_semantics_on_mariadb123()
        => VerifyIgnoredFiltersKeepQueryWideSemanticsAsync(
            IntegrationDatabaseTarget.MariaDb123,
            false,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Raw_sql_name_collision_keeps_bounded_identifier_on_mysql84()
        => VerifyRawSqlCollisionHasBoundedIdentifierAsync(IntegrationDatabaseTarget.MySql84, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Raw_sql_name_collision_keeps_bounded_identifier_on_mysql97()
        => VerifyRawSqlCollisionHasBoundedIdentifierAsync(IntegrationDatabaseTarget.MySql97, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Raw_sql_name_collision_keeps_bounded_identifier_on_mariadb1011()
        => VerifyRawSqlCollisionHasBoundedIdentifierAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Raw_sql_name_collision_keeps_bounded_identifier_on_mariadb114()
        => VerifyRawSqlCollisionHasBoundedIdentifierAsync(IntegrationDatabaseTarget.MariaDb114, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Raw_sql_name_collision_keeps_bounded_identifier_on_mariadb118()
        => VerifyRawSqlCollisionHasBoundedIdentifierAsync(IntegrationDatabaseTarget.MariaDb118, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Raw_sql_name_collision_keeps_bounded_identifier_on_mariadb123()
        => VerifyRawSqlCollisionHasBoundedIdentifierAsync(IntegrationDatabaseTarget.MariaDb123, CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task Supplied_runtime_model_preserves_source_metadata_on_mysql84()
        => VerifySuppliedRuntimeModelPreservesSourceMetadataAsync(
            IntegrationDatabaseTarget.MySql84,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task Supplied_runtime_model_preserves_source_metadata_on_mysql97()
        => VerifySuppliedRuntimeModelPreservesSourceMetadataAsync(
            IntegrationDatabaseTarget.MySql97,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task Supplied_runtime_model_preserves_source_metadata_on_mariadb1011()
        => VerifySuppliedRuntimeModelPreservesSourceMetadataAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task Supplied_runtime_model_preserves_source_metadata_on_mariadb114()
        => VerifySuppliedRuntimeModelPreservesSourceMetadataAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task Supplied_runtime_model_preserves_source_metadata_on_mariadb118()
        => VerifySuppliedRuntimeModelPreservesSourceMetadataAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task Supplied_runtime_model_preserves_source_metadata_on_mariadb123()
        => VerifySuppliedRuntimeModelPreservesSourceMetadataAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);
}
