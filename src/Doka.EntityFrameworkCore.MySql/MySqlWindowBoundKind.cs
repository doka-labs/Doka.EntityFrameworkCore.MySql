namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Contains only native endpoint operations admitted by the typed frame contract.</summary>
internal enum MySqlWindowBoundKind
{
    CurrentRow,
    UnboundedPreceding,
    UnboundedFollowing,
    Preceding,
    Following,
}
