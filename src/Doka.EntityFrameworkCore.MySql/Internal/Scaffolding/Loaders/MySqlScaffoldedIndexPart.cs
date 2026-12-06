namespace Doka.EntityFrameworkCore.MySql;

internal sealed record MySqlScaffoldedIndexPart(
    string? ColumnName,
    string? Expression,
    bool IsDescending,
    int? PrefixLength
);
