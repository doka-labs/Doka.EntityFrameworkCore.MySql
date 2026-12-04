namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Identifies provider-internal SQL shapes that cannot be represented by a regular
/// <see cref="SqlFunctionExpression" />.
/// </summary>
internal enum MySqlSentinelKind
{
    JsonSet,
    RegularExpression,
    Match,
    MatchBoolean,
    GroupConcat,
    OrderAscending,
    OrderDescending,
    GuidToString,
    StringJsonDecode,
    TimeSpanJsonDecode,
    IsNotTrue,
    DateTimeOffsetNow,
    DateTimeOffsetUtcNow,
    DateTimeOffsetDateTime,
    DateTimeOffsetUtcDateTime,
    DateTimeOffsetLocalDateTime,
    DateTimeOffsetConstruct,
    DateTimeOffsetToOffset,
    DateTimeOffsetSubtractTimeSpan,
    DateTimeDifferenceTicks,
    TimeDifferenceTicks,
    TimeOfDayTicks,
    LeftShift,
    RightShift,
    OnesComplement,
    DateAdd,
    TimeAdd,
}
