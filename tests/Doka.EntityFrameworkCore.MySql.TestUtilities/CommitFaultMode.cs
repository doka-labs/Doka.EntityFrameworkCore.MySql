namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Selects the exact COMMIT protocol boundary at which the proxy disconnects.
/// </summary>
public enum CommitFaultMode
{
    /// <summary>
    /// No COMMIT fault is armed.
    /// </summary>
    None,

    /// <summary>
    /// Drops the COMMIT request before it reaches the server and leaves the
    /// connection blackholed until the driver command timeout expires.
    /// </summary>
    BeforeRequest,

    /// <summary>
    /// Forwards COMMIT to the server, then resets the connection before the
    /// server response reaches the client.
    /// </summary>
    BeforeResponse,

    /// <summary>
    /// Forwards both COMMIT and its server response, then closes the connection.
    /// </summary>
    AfterResponse,
}
