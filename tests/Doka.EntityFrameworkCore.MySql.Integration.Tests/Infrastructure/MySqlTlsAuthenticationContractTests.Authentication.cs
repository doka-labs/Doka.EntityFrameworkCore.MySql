namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlTlsAuthenticationContractTests
{
    private async Task WithAuthenticationUsersAsync(
        string targetName,
        Func<MySqlConnection, SecurityProfile, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var profile = GetSecurityProfile(targetName);

        await using var administrativeConnection = new MySqlConnection(profile.ConnectionString);
        await administrativeConnection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await DropTestUsersAsync(administrativeConnection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await CreateTestUserAsync(
                    administrativeConnection,
                    PasswordUser,
                    requireClientCertificate: false,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            await CreateTestUserAsync(
                    administrativeConnection,
                    ClientCertificateUser,
                    requireClientCertificate: true,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            await scenario(administrativeConnection, profile, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await DropTestUsersAsync(administrativeConnection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyPasswordPluginAsync(
        MySqlConnection administrativeConnection,
        SecurityProfile profile,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var expectedPlugin = profile.ServerVersion.IsMariaDb
            ? "mysql_native_password"
            : "caching_sha2_password";

        // Act
        var plugin = await GetAuthenticationPluginAsync(administrativeConnection, PasswordUser, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(expectedPlugin, plugin);
    }

    private static async Task VerifyPasswordAuthenticationAsync(
        MySqlConnection administrativeConnection,
        SecurityProfile profile,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var passwordConnectionString = CreateUserConnectionString(
            profile.ConnectionString,
            PasswordUser,
            TestPassword);

        // Act
        var scalar = await QueryThroughProviderAsync(passwordConnectionString, profile.ServerVersion, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(1, scalar);
    }

    private static async Task VerifyWrongPasswordIsRejectedAsync(
        MySqlConnection administrativeConnection,
        SecurityProfile profile,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var wrongPassword = CreateUserConnectionString(
            profile.ConnectionString,
            PasswordUser,
            "wrong_password");

        // Act
        var failure = await RecordOpenFailureAsync(wrongPassword, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.IsType<MySqlException>(failure);
    }

    private static async Task VerifyClientCertificateAuthenticationAsync(
        MySqlConnection administrativeConnection,
        SecurityProfile profile,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var clientCertificateConnectionString = CreateClientCertificateConnectionString(profile);

        // Act
        var scalar = await QueryThroughProviderAsync(
                clientCertificateConnectionString,
                profile.ServerVersion,
                cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(1, scalar);
    }

    private static async Task VerifyMissingClientCertificateIsRejectedAsync(
        MySqlConnection administrativeConnection,
        SecurityProfile profile,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var missingClientCertificate =
            new MySqlConnectionStringBuilder(CreateClientCertificateConnectionString(profile))
            {
                SslCert = string.Empty,
                SslKey = string.Empty,
            };

        // Act
        var failure = await RecordOpenFailureAsync(missingClientCertificate.ConnectionString, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.IsType<MySqlException>(failure);
    }

    private static string CreateClientCertificateConnectionString(
        SecurityProfile profile
    ) => new MySqlConnectionStringBuilder(
        CreateUserConnectionString(profile.ConnectionString, ClientCertificateUser, TestPassword))
    {
        SslCert = profile.TlsOptions.ClientCertificateFile,
        SslKey = profile.TlsOptions.ClientKeyFile,
    }.ConnectionString;

    private static async Task CreateTestUserAsync(
        MySqlConnection connection,
        string user,
        bool requireClientCertificate,
        CancellationToken cancellationToken
    )
    {
        await using (var createCommand = connection.CreateCommand())
        {
            createCommand.CommandText = $"CREATE USER '{user}'@'%' IDENTIFIED BY '{TestPassword}'"
                + (requireClientCertificate
                    ? " REQUIRE X509;"
                    : ";");

            _ = await createCommand
                .ExecuteNonQueryAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        await using var grantCommand = connection.CreateCommand();
        grantCommand.CommandText = $"GRANT SELECT ON `doka_provider`.* TO '{user}'@'%';";
        _ = await grantCommand
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<string> GetAuthenticationPluginAsync(
        MySqlConnection connection,
        string user,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT plugin FROM mysql.user WHERE User = @user AND Host = '%';";
        command.Parameters.AddWithValue("@user", user);

        return Assert.IsType<string>(
            await command
                .ExecuteScalarAsync(cancellationToken)
                .ConfigureAwait(false));
    }

    private static async Task DropTestUsersAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP USER IF EXISTS '{PasswordUser}'@'%', '{ClientCertificateUser}'@'%';";
        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
