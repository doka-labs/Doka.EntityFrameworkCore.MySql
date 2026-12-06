using System.Net;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlTlsAuthenticationContractTests
{
    private async Task WithCertificateValidationUserAsync(
        string targetName,
        Func<string, SecurityProfile, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var profile = GetSecurityProfile(targetName);

        await using var administrativeConnection = new MySqlConnection(profile.ConnectionString);
        await administrativeConnection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await DropUserAsync(administrativeConnection, CertificateValidationUser, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            // MySqlConnector can authenticate MariaDB's zero-configuration TLS
            // fingerprint with a shared password. This isolated empty-password
            // account removes that fallback so these cases test X.509 alone.
            await using (var createCommand = administrativeConnection.CreateCommand())
            {
                createCommand.CommandText = $"CREATE USER '{CertificateValidationUser}'@'%';";
                _ = await createCommand
                    .ExecuteNonQueryAsync(cancellationToken)
                    .ConfigureAwait(false);
            }

            var userConnectionString = CreateUserConnectionString(
                profile.ConnectionString,
                CertificateValidationUser,
                string.Empty);

            await scenario(userConnectionString, profile, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await DropUserAsync(administrativeConnection, CertificateValidationUser, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyUntrustedAuthorityIsRejectedAsync(
        string userConnectionString,
        SecurityProfile profile,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var untrustedAuthority = new MySqlConnectionStringBuilder(userConnectionString)
        {
            SslCa = profile.TlsOptions.UntrustedCaCertificateFile,
            SslMode = MySqlSslMode.VerifyCA,
        };

        // Act
        var failure = await RecordOpenFailureAsync(untrustedAuthority.ConnectionString, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.IsType<MySqlException>(failure);
    }

    private static async Task VerifyHostNameMismatchIsRejectedAsync(
        string userConnectionString,
        SecurityProfile profile,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var hostNameMismatch = new MySqlConnectionStringBuilder(userConnectionString)
        {
            Server = IPAddress.Loopback.ToString(),
        };

        // Act
        var failure = await RecordOpenFailureAsync(hostNameMismatch.ConnectionString, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.IsType<MySqlException>(failure);
    }

    private static async Task VerifyEncryptedTransportAsync(
        string connectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var cipherCommand = connection.CreateCommand();
        cipherCommand.CommandText = "SHOW STATUS LIKE 'Ssl_cipher';";

        // Act
        await using var reader = await cipherCommand
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        var hasCipherRow = await reader
            .ReadAsync(cancellationToken)
            .ConfigureAwait(false);

        // WHY: The cipher value can only be read from a positioned reader. This
        // guard validates fixture output before the independent provider query.
        Assert.True(hasCipherRow);

        var cipher = reader.GetString(1);

        await using var context = new SecurityContractContext(
            IntegrationTestDbContextOptions
                .Create<SecurityContractContext>()
                .UseMySql(connectionString, serverVersion)
                .Options);

        var scalar = await context
            .Database
            .SqlQueryRaw<int>("SELECT 1 AS Value")
            .SingleAsync(cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(cipher));
        Assert.Equal(1, scalar);
    }
}
