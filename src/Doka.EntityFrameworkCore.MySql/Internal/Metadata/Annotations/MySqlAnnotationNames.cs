namespace Doka.EntityFrameworkCore.MySql;

internal static class MySqlAnnotationNames
{
    public const string Prefix = "Doka:MySql:";

    public const string GuidFormat = Prefix + nameof(GuidFormat);

    public const string ValueGenerationStrategy = Prefix + nameof(ValueGenerationStrategy);

    public const string CharSet = Prefix + nameof(CharSet);

    public const string StorageEngine = Prefix + nameof(StorageEngine);

    public const string SpatialReferenceSystemId = Prefix + nameof(SpatialReferenceSystemId);

    public const string SpatialIndex = Prefix + nameof(SpatialIndex);

    public const string FullTextIndex = Prefix + nameof(FullTextIndex);

    public const string HiLoSequenceName = Prefix + nameof(HiLoSequenceName);

    public const string Invisible = Prefix + nameof(Invisible);

    public const string IndexPrefixLength = Prefix + nameof(IndexPrefixLength);

    public const string Collation = Prefix + nameof(Collation);

    public const string RequiresExplicitBackfill = Prefix + nameof(RequiresExplicitBackfill);

    public const string ScaffoldingCheckConstraints = Prefix + nameof(ScaffoldingCheckConstraints);

    public const string ScaffoldingIndexParts = Prefix + nameof(ScaffoldingIndexParts);

    public const string IsTemporal = Prefix + nameof(IsTemporal);

    public const string TemporalHistoryTableName = Prefix + nameof(TemporalHistoryTableName);

    public const string TemporalHistoryTableSchema = Prefix + nameof(TemporalHistoryTableSchema);

    public const string TemporalPeriodStartPropertyName = Prefix + nameof(TemporalPeriodStartPropertyName);

    public const string TemporalPeriodEndPropertyName = Prefix + nameof(TemporalPeriodEndPropertyName);

    public const string TemporalOperation = Prefix + nameof(TemporalOperation);

    public const string TemporalPointInTime = Prefix + nameof(TemporalPointInTime);

    public const string TemporalRangeStart = Prefix + nameof(TemporalRangeStart);

    public const string TemporalRangeEnd = Prefix + nameof(TemporalRangeEnd);

    public const string TemporalHistoryTable = Prefix + nameof(TemporalHistoryTable);

    public const string TemporalHistorySchema = Prefix + nameof(TemporalHistorySchema);

    public const string TemporalPeriodStartColumn = Prefix + nameof(TemporalPeriodStartColumn);

    public const string TemporalPeriodEndColumn = Prefix + nameof(TemporalPeriodEndColumn);

    public const string TemporalSourceIsTemporal = Prefix + nameof(TemporalSourceIsTemporal);

    public const string TemporalSourceIsGenerated = Prefix + nameof(TemporalSourceIsGenerated);

    public const string TemporalSourceHistoryTable = Prefix + nameof(TemporalSourceHistoryTable);

    public const string TemporalSourceHistorySchema = Prefix + nameof(TemporalSourceHistorySchema);

    public const string TemporalSourcePeriodStartColumn = Prefix + nameof(TemporalSourcePeriodStartColumn);

    public const string TemporalSourcePeriodEndColumn = Prefix + nameof(TemporalSourcePeriodEndColumn);

    public const string IsApplicationTime = Prefix + nameof(IsApplicationTime);

    public const string ApplicationTimePeriodName = Prefix + nameof(ApplicationTimePeriodName);

    public const string ApplicationTimePeriodStartPropertyName =
        Prefix + nameof(ApplicationTimePeriodStartPropertyName);

    public const string ApplicationTimePeriodEndPropertyName = Prefix + nameof(ApplicationTimePeriodEndPropertyName);

    public const string ApplicationTimePeriodStartColumn = Prefix + nameof(ApplicationTimePeriodStartColumn);

    public const string ApplicationTimePeriodEndColumn = Prefix + nameof(ApplicationTimePeriodEndColumn);

    public const string ApplicationTimeWithoutOverlaps = Prefix + nameof(ApplicationTimeWithoutOverlaps);

    public const string ApplicationTimeKeyWithoutOverlaps = Prefix + nameof(ApplicationTimeKeyWithoutOverlaps);

    public const string ApplicationTimeIndexWithoutOverlaps = Prefix + nameof(ApplicationTimeIndexWithoutOverlaps);

    public const string ApplicationTimeConstraintPeriodName = Prefix + nameof(ApplicationTimeConstraintPeriodName);

    public const string ApplicationTimeOperation = Prefix + nameof(ApplicationTimeOperation);

    public const string ApplicationTimeRangeStart = Prefix + nameof(ApplicationTimeRangeStart);

    public const string ApplicationTimeRangeEnd = Prefix + nameof(ApplicationTimeRangeEnd);

    public const string ApplicationTimeSourceIsApplicationTime =
        Prefix + nameof(ApplicationTimeSourceIsApplicationTime);

    public const string ApplicationTimeSourcePeriodName = Prefix + nameof(ApplicationTimeSourcePeriodName);

    public const string ApplicationTimeSourcePeriodStartColumn =
        Prefix + nameof(ApplicationTimeSourcePeriodStartColumn);

    public const string ApplicationTimeSourcePeriodEndColumn = Prefix + nameof(ApplicationTimeSourcePeriodEndColumn);

    public const string ApplicationTimeSourceWithoutOverlaps = Prefix + nameof(ApplicationTimeSourceWithoutOverlaps);
}
