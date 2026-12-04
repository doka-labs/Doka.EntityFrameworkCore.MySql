namespace Doka.EntityFrameworkCore.MySql;

/// <summary>Identifies the one locking policy of an executed direct SELECT block.</summary>
internal enum MySqlLockingReadMode
{
    None,
    Update,
    Share,
    NoWait,
    SkipLocked,
}
