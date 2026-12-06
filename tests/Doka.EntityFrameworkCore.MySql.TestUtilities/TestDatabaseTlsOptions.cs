namespace Doka.EntityFrameworkCore.MySql.TestUtilities;

/// <summary>
/// Exposes only the client-side files required to exercise the test-owned TLS profile.
/// </summary>
/// <param name="CaCertificateFile">The trusted certificate-authority PEM file.</param>
/// <param name="UntrustedCaCertificateFile">A separate CA used by rejection tests.</param>
/// <param name="ClientCertificateFile">The client certificate PEM file.</param>
/// <param name="ClientKeyFile">The access-restricted client private-key PEM file.</param>
public sealed record TestDatabaseTlsOptions(
    string CaCertificateFile,
    string UntrustedCaCertificateFile,
    string ClientCertificateFile,
    string ClientKeyFile
);
