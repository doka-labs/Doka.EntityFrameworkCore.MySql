namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Application-time definition reconstructed from one MariaDB table.
/// </summary>
internal sealed class MariaDbApplicationTimeDefinition
{
    public MariaDbApplicationTimeDefinition(
        string periodName,
        string startColumnName,
        string endColumnName
    )
    {
        PeriodName = periodName;
        StartColumnName = startColumnName;
        EndColumnName = endColumnName;
    }

    public string PeriodName { get; }

    public string StartColumnName { get; }

    public string EndColumnName { get; }

    public List<string> WithoutOverlapsConstraints { get; } = [];
}
