namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Selects the transport-security profile owned by the test infrastructure.
/// </summary>
public enum TestDatabaseSecurityProfile
{
    /// <summary>
    /// Uses the container image's default unencrypted test endpoint.
    /// </summary>
    PlainText = 0,

    /// <summary>
    /// Requires a test-owned certificate authority and encrypted transport.
    /// </summary>
    TlsRequired = 1,
}
