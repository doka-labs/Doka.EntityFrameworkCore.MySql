namespace Doka.EntityFrameworkCore.MySql;

internal sealed record MySqlApplicationTimeTableMetadata(
    string PeriodName,
    string PeriodStartColumn,
    string PeriodEndColumn,
    bool WithoutOverlaps
);
