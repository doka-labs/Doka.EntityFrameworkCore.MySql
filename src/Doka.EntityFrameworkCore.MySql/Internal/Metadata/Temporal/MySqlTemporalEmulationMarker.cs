namespace Doka.EntityFrameworkCore.MySql;

internal sealed record MySqlTemporalEmulationMarker(
    string? HistorySchema,
    string HistoryTable,
    string PeriodStartColumn,
    string PeriodEndColumn
);
