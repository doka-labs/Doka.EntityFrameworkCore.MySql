namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies encrypted transport, certificate validation, password authentication,
/// and mutual-TLS authentication against test-owned security profiles.
/// </summary>
[Collection(TlsDatabaseTestGroup.Name)]
[Trait("Category", "SecurityConfigurationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed partial class MySqlTlsAuthenticationContractTests
{
    private const string PasswordUser = "doka_password_contract";
    private const string ClientCertificateUser = "doka_x509_contract";
    private const string CertificateValidationUser = "doka_certificate_contract";
    private const string LifecycleCallbackUser = "doka_lifecycle_callbacks";
    private const string InitialLifecyclePassword = "doka_lifecycle_password_1";
    private const string RotatedLifecyclePassword = "doka_lifecycle_password_2";
    private const string TestPassword = "doka_test_password";
    private readonly TlsDatabaseFixture _fixture;

    /// <summary>
    /// Initializes the contract with the test-owned TLS database fixture.
    /// </summary>
    /// <param name="fixture">The initialized TLS database fixture.</param>
    public MySqlTlsAuthenticationContractTests(
        TlsDatabaseFixture fixture
    )
    {
        _fixture = fixture;
    }

    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies the verified transport negotiates a cipher and serves provider queries.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Verified_transport_negotiates_a_cipher_and_serves_provider_queries(
        string targetName
    )
    {
        var profile = GetSecurityProfile(targetName);

        return VerifyEncryptedTransportAsync(profile.ConnectionString, profile.ServerVersion, CancellationToken.None);
    }

    /// <summary>Verifies the server rejects a client that disables TLS.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public async Task Disabled_tls_is_rejected(
        string targetName
    )
    {
        // Arrange
        var profile = GetSecurityProfile(targetName);
        var disabledTls = new MySqlConnectionStringBuilder(profile.ConnectionString)
        {
            Pooling = false,
            SslMode = MySqlSslMode.Disabled,
        };

        // Act
        var failure = await RecordOpenFailureAsync(disabledTls.ConnectionString, CancellationToken.None)
            .ConfigureAwait(false);

        // Assert
        Assert.IsType<MySqlException>(failure);
    }

    /// <summary>Verifies a server certificate from an untrusted authority is rejected.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Untrusted_certificate_authority_is_rejected(
        string targetName
    ) => WithCertificateValidationUserAsync(
        targetName,
        VerifyUntrustedAuthorityIsRejectedAsync,
        CancellationToken.None);

    /// <summary>Verifies a server certificate that does not match the host name is rejected.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Certificate_host_name_mismatch_is_rejected(
        string targetName
    ) => WithCertificateValidationUserAsync(
        targetName,
        VerifyHostNameMismatchIsRejectedAsync,
        CancellationToken.None);

    /// <summary>Verifies a password account uses the default authentication plugin of its engine.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Password_account_uses_the_default_authentication_plugin_of_the_engine(
        string targetName
    ) => WithAuthenticationUsersAsync(targetName, VerifyPasswordPluginAsync, CancellationToken.None);

    /// <summary>Verifies password authentication serves provider queries.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Password_authentication_serves_provider_queries(
        string targetName
    ) => WithAuthenticationUsersAsync(targetName, VerifyPasswordAuthenticationAsync, CancellationToken.None);

    /// <summary>Verifies a wrong password is rejected.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Wrong_password_is_rejected(
        string targetName
    ) => WithAuthenticationUsersAsync(targetName, VerifyWrongPasswordIsRejectedAsync, CancellationToken.None);

    /// <summary>Verifies client-certificate authentication serves provider queries.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Client_certificate_authentication_serves_provider_queries(
        string targetName
    ) => WithAuthenticationUsersAsync(
        targetName,
        VerifyClientCertificateAuthenticationAsync,
        CancellationToken.None);

    /// <summary>Verifies an account that requires a client certificate rejects a client without one.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Missing_client_certificate_is_rejected(
        string targetName
    ) => WithAuthenticationUsersAsync(
        targetName,
        VerifyMissingClientCertificateIsRejectedAsync,
        CancellationToken.None);

    /// <summary>Verifies connection-level callbacks apply to every database lifecycle operation.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Connection_callbacks_apply_to_every_database_lifecycle_operation(
        string targetName
    )
    {
        var profile = GetSecurityProfile(targetName);

        return VerifyConnectionLifecycleCallbacksAsync(
            profile.ConnectionString,
            profile.TlsOptions,
            profile.ServerVersion,
            CancellationToken.None);
    }

    /// <summary>Verifies data-source callbacks and password rotation apply to every lifecycle operation.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Data_source_callbacks_and_password_rotation_apply_to_every_database_lifecycle_operation(
        string targetName
    )
    {
        var profile = GetSecurityProfile(targetName);

        return VerifyDataSourceLifecycleCallbacksAsync(
            profile.ConnectionString,
            profile.TlsOptions,
            profile.ServerVersion,
            CancellationToken.None);
    }

    private SecurityProfile GetSecurityProfile(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
        var endpoint = _fixture.GetEndpoint(target);

        return new SecurityProfile(
            endpoint.ConnectionString,
            endpoint.TlsOptions
            ?? throw new InvalidOperationException($"The TLS fixture has no client material for {targetName}."),
            IntegrationTestEnvironment.GetServerVersion(target));
    }

    private static async Task DropUserAsync(
        MySqlConnection connection,
        string user,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP USER IF EXISTS '{user}'@'%';";
        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static string CreateUserConnectionString(
        string administrativeConnectionString,
        string user,
        string password
    )
    {
        return new MySqlConnectionStringBuilder(administrativeConnectionString)
        {
            UserID = user,
            Password = password,
            Pooling = false,
        }.ConnectionString;
    }

    private static async Task<int> QueryThroughProviderAsync(
        string connectionString,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        await using var context = new SecurityContractContext(
            IntegrationTestDbContextOptions
                .Create<SecurityContractContext>()
                .UseMySql(connectionString, serverVersion)
                .Options);

        return await context
            .Database
            .SqlQueryRaw<int>("SELECT 1 AS Value")
            .SingleAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<Exception?> RecordOpenFailureAsync(
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new MySqlConnection(connectionString);

        return await Record

            // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
            // ReSharper disable once AccessToDisposedClosure
            .ExceptionAsync(() => connection.OpenAsync(cancellationToken))
            .ConfigureAwait(false);
    }

    private sealed record SecurityProfile(
        string ConnectionString,
        TestDatabaseTlsOptions TlsOptions,
        MySqlServerVersion ServerVersion
    );

    private sealed class SecurityContractContext : DbContext
    {
        public SecurityContractContext(
            DbContextOptions<SecurityContractContext> options
        ) : base(options) { }
    }
}
