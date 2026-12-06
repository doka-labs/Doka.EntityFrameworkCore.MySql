using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlTlsAuthenticationContractTests
{
    private static async Task VerifyConnectionLifecycleCallbacksAsync(
        string administrativeConnectionString,
        TestDatabaseTlsOptions tlsOptions,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var databaseName = $"doka_connection_callbacks_{Guid.NewGuid():N}"[..48];
        var builder = CreateLifecycleConnectionString(
            administrativeConnectionString,
            databaseName);

        var password = builder.Password;
        builder.Password = string.Empty;
        using var clientCertificate = X509Certificate2.CreateFromPemFile(
            tlsOptions.ClientCertificateFile,
            tlsOptions.ClientKeyFile);

        using var certificateAuthority = X509CertificateLoader.LoadCertificateFromFile(
            tlsOptions.CaCertificateFile);

        var certificateCallbackCount = 0;
        var clientCertificateCallbackCount = 0;
        var passwordCallbackCount = 0;
        await using var connection = new MySqlConnection(builder.ConnectionString);
        connection.RemoteCertificateValidationCallback = (_, certificate, _, errors) =>
        {
            Interlocked.Increment(ref certificateCallbackCount);
            return ValidateTestServerCertificate(
                certificate,
                errors,

                // WHY: The connection invokes this callback only while it is used inside this method.
                // ReSharper disable once AccessToDisposedClosure
                certificateAuthority);
        };

        connection.ProvideClientCertificatesCallback = certificates =>
        {
            Interlocked.Increment(ref clientCertificateCallbackCount);

            // WHY: This expression is built and evaluated inside the method, before the using scope of the
            // captured resource ends.
            // ReSharper disable once AccessToDisposedClosure
            certificates.Add(clientCertificate);
            return ValueTask.CompletedTask;
        };

        connection.ProvidePasswordCallback = _ =>
        {
            Interlocked.Increment(ref passwordCallbackCount);
            return password;
        };

        // Act
        var options = IntegrationTestDbContextOptions
            .Create<SecurityContractContext>()
            .UseMySql(connection, serverVersion)
            .Options;

        var lifecycle = await RunLifecycleOperationsAsync(options, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        AssertCompleteLifecycle(lifecycle);
        Assert.True(certificateCallbackCount >= 6);
        Assert.True(clientCertificateCallbackCount >= 6);
        Assert.True(passwordCallbackCount >= 6);
        Assert.Equal(ConnectionState.Closed, connection.State);
    }

    private static async Task VerifyDataSourceLifecycleCallbacksAsync(
        string administrativeConnectionString,
        TestDatabaseTlsOptions tlsOptions,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var databaseName = $"doka_data_source_callbacks_{Guid.NewGuid():N}"[..48];
        var builder = CreateLifecycleConnectionString(administrativeConnectionString, databaseName);
        builder.UserID = LifecycleCallbackUser;
        builder.Password = string.Empty;
        using var clientCertificate = X509Certificate2.CreateFromPemFile(
            tlsOptions.ClientCertificateFile,
            tlsOptions.ClientKeyFile);

        using var certificateAuthority = X509CertificateLoader.LoadCertificateFromFile(tlsOptions.CaCertificateFile);
        var certificateCallbackCount = 0;
        var clientCertificateCallbackCount = 0;
        var passwordProviderCount = 0;
        var connectionOpenedCallbackCount = 0;
        var currentPassword = InitialLifecyclePassword;
        var rotatedPasswordPublished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var administrativeConnection = new MySqlConnection(administrativeConnectionString);
        await administrativeConnection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await DropUserAsync(administrativeConnection, LifecycleCallbackUser, cancellationToken)
            .ConfigureAwait(false);

        await CreateLifecycleCallbackUserAsync(administrativeConnection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await using var dataSource = new MySqlDataSourceBuilder(builder.ConnectionString)
                .UseRemoteCertificateValidationCallback((_,
                    certificate,
                    _,
                    errors) =>
                {
                    Interlocked.Increment(ref certificateCallbackCount);

                    // WHY: This expression is built and evaluated inside the method, before the using scope of the
                    // captured resource ends.
                    // ReSharper disable once AccessToDisposedClosure
                    return ValidateTestServerCertificate(certificate, errors, certificateAuthority);
                })
                .UseClientCertificatesCallback(certificates =>
                {
                    Interlocked.Increment(ref clientCertificateCallbackCount);

                    // WHY: This expression is built and evaluated inside the method, before the using scope of the
                    // captured resource ends.
                    // ReSharper disable once AccessToDisposedClosure
                    certificates.Add(clientCertificate);
                    return ValueTask.CompletedTask;
                })
                .UsePeriodicPasswordProvider(
                    (_,
                        _) =>
                    {
                        Interlocked.Increment(ref passwordProviderCount);

                        // WHY: The test rotates the captured password; the provider callback must read the current value.
                        // ReSharper disable once AccessToModifiedClosure
                        var password = Volatile.Read(ref currentPassword);

                        if (password == RotatedLifecyclePassword)
                        {
                            rotatedPasswordPublished.TrySetResult();
                        }

                        return ValueTask.FromResult(password);
                    },
                    TimeSpan.FromMilliseconds(50),
                    TimeSpan.FromMilliseconds(50))
                .UseConnectionOpenedCallback((_,
                    _) =>
                {
                    Interlocked.Increment(ref connectionOpenedCallbackCount);
                    return ValueTask.CompletedTask;
                })
                .Build();

            // Act
            var options = IntegrationTestDbContextOptions
                .Create<SecurityContractContext>()
                .UseMySql(dataSource, serverVersion)
                .Options;

            // WHY: The rotated password must serve the same lifecycle the initial
            // password served, so both runs belong to one rotation scenario.
            var lifecycleBeforeRotation = await RunLifecycleOperationsAsync(options, cancellationToken)
                .ConfigureAwait(false);

            await RotateLifecycleCallbackPasswordAsync(administrativeConnection, cancellationToken)
                .ConfigureAwait(false);

            Volatile.Write(ref currentPassword, RotatedLifecyclePassword);
            await rotatedPasswordPublished
                .Task
                .WaitAsync(TimeSpan.FromSeconds(10), cancellationToken)
                .ConfigureAwait(false);

            var lifecycleAfterRotation = await RunLifecycleOperationsAsync(options, cancellationToken)
                .ConfigureAwait(false);

            // Assert
            AssertCompleteLifecycle(lifecycleBeforeRotation);
            AssertCompleteLifecycle(lifecycleAfterRotation);
            Assert.True(certificateCallbackCount >= 12);
            Assert.True(clientCertificateCallbackCount >= 12);
            Assert.True(passwordProviderCount >= 2);
            Assert.True(connectionOpenedCallbackCount >= 12);
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await DropUserAsync(administrativeConnection, LifecycleCallbackUser, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static MySqlConnectionStringBuilder CreateLifecycleConnectionString(
        string administrativeConnectionString,
        string databaseName
    ) => new(administrativeConnectionString)
    {
        Database = databaseName,
        GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
        Pooling = false,
        SslCa = string.Empty,
        SslMode = MySqlSslMode.Required,
    };

    private static bool ValidateTestServerCertificate(
        X509Certificate? certificate,
        SslPolicyErrors errors,
        X509Certificate2 certificateAuthority
    )
    {
        if (certificate is null
            || (errors
                & (SslPolicyErrors.RemoteCertificateNameMismatch
                    | SslPolicyErrors.RemoteCertificateNotAvailable))
            != 0)
        {
            return false;
        }

        using var serverCertificate = new X509Certificate2(certificate);
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(certificateAuthority);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;

        return chain.Build(serverCertificate);
    }

    private static async Task<LifecycleObservation> RunLifecycleOperationsAsync(
        DbContextOptions<SecurityContractContext> options,
        CancellationToken cancellationToken
    )
    {
        await using var context = new SecurityContractContext(options);
        var creator = context.GetService<IRelationalDatabaseCreator>();

        try
        {
            // WHY: Creation and deletion use the same callback-bearing connection
            // configuration so every server-level operation must preserve it.
            var existedBefore = await creator
                .ExistsAsync(cancellationToken)
                .ConfigureAwait(false);

            await creator
                .CreateAsync(cancellationToken)
                .ConfigureAwait(false);

            var existedAfterCreate = await creator
                .ExistsAsync(cancellationToken)
                .ConfigureAwait(false);

            var hadTables = await creator
                .HasTablesAsync(cancellationToken)
                .ConfigureAwait(false);

            await creator
                .DeleteAsync(cancellationToken)
                .ConfigureAwait(false);

            var existsAfterDelete = await creator
                .ExistsAsync(cancellationToken)
                .ConfigureAwait(false);

            return new LifecycleObservation(existedBefore, existedAfterCreate, hadTables, existsAfterDelete);
        }
        finally
        {
            if (await creator
                .ExistsAsync(CancellationToken.None)
                .ConfigureAwait(false))
            {
                await creator
                    .DeleteAsync(CancellationToken.None)
                    .ConfigureAwait(false);
            }
        }
    }

    private static void AssertCompleteLifecycle(
        LifecycleObservation observation
    )
    {
        Assert.False(observation.ExistedBefore);
        Assert.True(observation.ExistedAfterCreate);
        Assert.False(observation.HadTables);
        Assert.False(observation.ExistsAfterDelete);
    }

    private static async Task CreateLifecycleCallbackUserAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using (var createCommand = connection.CreateCommand())
        {
            createCommand.CommandText = $"CREATE USER '{LifecycleCallbackUser}'@'%' "
                + $"IDENTIFIED BY '{InitialLifecyclePassword}' REQUIRE X509;";

            _ = await createCommand
                .ExecuteNonQueryAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        await using var grantCommand = connection.CreateCommand();
        grantCommand.CommandText = $"GRANT CREATE, DROP, SELECT ON *.* TO '{LifecycleCallbackUser}'@'%';";
        _ = await grantCommand
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task RotateLifecycleCallbackPasswordAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER USER '{LifecycleCallbackUser}'@'%' "
            + $"IDENTIFIED BY '{RotatedLifecyclePassword}';";

        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private sealed record LifecycleObservation(
        bool ExistedBefore,
        bool ExistedAfterCreate,
        bool HadTables,
        bool ExistsAfterDelete
    );
}
