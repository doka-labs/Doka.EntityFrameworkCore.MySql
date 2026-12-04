namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Equality comparer for (TableName, ColumnName) tuples with case-insensitive column
/// name comparison. Table names are compared case-sensitively because MySQL respects
/// the underlying filesystem case-sensitivity for table identifiers; column names in
/// MariaDB CHECK_CLAUSE entries may differ in case from the declared column.
/// </summary>
internal sealed class CaseInsensitiveColumnTupleComparer : IEqualityComparer<(string TableName, string ColumnName)>
{
    public static readonly CaseInsensitiveColumnTupleComparer Instance = new();

    public bool Equals(
        (string TableName, string ColumnName) x,
        (string TableName, string ColumnName) y
    )
    {
        return string.Equals(x.TableName, y.TableName, StringComparison.Ordinal)
            && string.Equals(x.ColumnName, y.ColumnName, StringComparison.OrdinalIgnoreCase);
    }

    public int GetHashCode(
        (string TableName, string ColumnName) obj
    )
    {
        return HashCode.Combine(
            StringComparer.Ordinal.GetHashCode(obj.TableName),
            StringComparer.OrdinalIgnoreCase.GetHashCode(obj.ColumnName));
    }
}
