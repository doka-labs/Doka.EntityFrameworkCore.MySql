namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Provider behaviors whose implementation route depends on the configured
/// engine profile.
/// </summary>
internal enum ProviderCapability
{
    SchemaOperations,
    JsonColumns,
    NativeUuidColumns,
    CheckConstraints,
    DescendingIndexes,
    FilteredIndexes,
    FunctionalIndexes,
    IndexPrefixLengths,
    ReturningClause,
    Savepoints,
    GeneratedColumnNullabilityClause,
    VirtualGeneratedColumns,
    StoredGeneratedColumns,
    SpatialColumnSridEnforcement,
    CommonTableExpressions,
    TemporalTables,
    ApplicationTimePeriods,
    BitemporalTables,
    Sequences,
    RenameColumn,
    RenameIndex,
    ExpressionDefaults,
    PreparedDdl,
    AtomicDdl,
    TransactionalDdl,
    LateralDerivedTables,
    SelfReferencingMutations,
    FunctionalIndexScaffolding,
}
