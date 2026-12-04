namespace Doka.EntityFrameworkCore.MySql;

internal sealed record MySqlTemporalTableMetadata(
    string? HistoryTable,
    string? HistorySchema,
    string PeriodStartColumn,
    string PeriodEndColumn
);
