namespace Doka.EntityFrameworkCore.MySql;

/// <summary>
/// Describes how the provider supplies a capability on one engine profile.
/// </summary>
internal enum ProviderSupportStatus
{
    Native,
    Emulated,
    UnsupportedByEngine,
}
