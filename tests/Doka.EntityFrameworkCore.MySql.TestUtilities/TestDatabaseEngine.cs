namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Identifies the database image family used for local provisioning.
/// </summary>
public enum TestDatabaseEngine
{
    /// <summary>
    /// Identifies Oracle MySQL Server.
    /// </summary>
    MySql = 0,

    /// <summary>
    /// Identifies MariaDB Server.
    /// </summary>
    MariaDb = 1,
}
