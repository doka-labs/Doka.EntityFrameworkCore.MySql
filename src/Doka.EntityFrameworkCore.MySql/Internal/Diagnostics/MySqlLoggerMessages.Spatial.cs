namespace Doka.EntityFrameworkCore.MySql;

internal static partial class MySqlLoggerMessages
{
    private static readonly Action<ILogger, string, Exception?> s_missingSpatialPackageDuringScaffolding =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            MySqlEventId.MissingSpatialPackageDuringScaffolding,
            "Skipping a spatial column during reverse engineering because the optional "
            + "Doka.EntityFrameworkCore.MySql.NetTopologySuite package is not active in the "
            + "design-time service graph. ObjectScopeId={ObjectScopeId}");

    private static readonly Action<ILogger, string, string, Exception?> s_invalidSpatialIndexConfiguration =
        LoggerMessage.Define<string, string>(
            LogLevel.Error,
            MySqlEventId.InvalidSpatialIndexConfiguration,
            "Spatial index configuration violates the supported provider contract. "
            + "ObjectScopeId={ObjectScopeId} Reason={Reason}");

    private static readonly Action<ILogger, string, Exception?> s_missingSpatialTranslation =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            MySqlEventId.MissingSpatialTranslation,
            "No supported spatial translation exists for '{MemberOrMethod}'.");

    private static readonly Action<ILogger, int, int, Exception?> s_spatialSridMismatchDetected =
        LoggerMessage.Define<int, int>(
            LogLevel.Warning,
            MySqlEventId.SpatialSridMismatchDetected,
            "ST_Distance arguments declare different SRIDs "
            + "(FirstSrid={FirstSrid}, SecondSrid={SecondSrid}). "
            + "MySQL rejects the mismatch with a hard error; MariaDB treats "
            + "both inputs as Cartesian and returns a numerically meaningless result. "
            + "Use ST_Transform or align the SRIDs before invoking Distance.");

    public static void MissingSpatialPackageDuringScaffolding(
        ILogger logger,
        string table,
        string column
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(column);

        if (!logger.IsEnabled(LogLevel.Warning))
        {
            return;
        }

        s_missingSpatialPackageDuringScaffolding(
            logger,
            MySqlDiagnosticScopeId.Create(table, column),
            null);
    }

    public static void InvalidSpatialIndexConfiguration(
        ILogger logger,
        string index,
        string reason
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        ArgumentNullException.ThrowIfNull(index);

        if (!logger.IsEnabled(LogLevel.Error))
        {
            return;
        }

        s_invalidSpatialIndexConfiguration(
            logger,
            MySqlDiagnosticScopeId.Create(index),
            reason,
            null);
    }

    public static void MissingSpatialTranslation(
        ILogger logger,
        string memberOrMethod
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberOrMethod);

        s_missingSpatialTranslation(logger, memberOrMethod, null);
    }

    public static void SpatialSridMismatchDetected(
        ILogger logger,
        int firstSrid,
        int secondSrid
    )
    {
        ArgumentNullException.ThrowIfNull(logger);

        s_spatialSridMismatchDetected(logger, firstSrid, secondSrid, null);
    }
}
