namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Owns the one server session shared by independently isolated test classes.
/// </summary>
internal sealed class IntegrationDatabaseFixture : IAsyncLifetime
{
    private TestDatabaseSession? _session;

    /// <summary>Starts the selected server targets once for this test run.</summary>
    /// <returns>A task that completes when all selected targets are ready.</returns>
    public async Task InitializeAsync()
    {
        var requests = IntegrationTestEnvironment
            .GetSelectedTargets()
            .Select(IntegrationTestEnvironment.CreateRequest)
            .ToArray();

        var session = await TestDatabaseSession
            .StartAsync(requests, CancellationToken.None)
            .ConfigureAwait(false);

        try
        {
            IntegrationTestEnvironment.Initialize(session);
            _session = session;
        }
        catch
        {
            await session
                .DisposeAsync()
                .ConfigureAwait(false);

            throw;
        }
    }

    /// <summary>Drops class databases and stops the test-owned servers.</summary>
    /// <returns>A task that completes after cleanup.</returns>
    public async Task DisposeAsync()
    {
        if (_session is null)
        {
            return;
        }

        var session = _session;
        _session = null;

        try
        {
            await IntegrationTestEnvironment
                .ResetAsync(session)
                .ConfigureAwait(false);
        }
        finally
        {
            await session
                .DisposeAsync()
                .ConfigureAwait(false);
        }
    }
}
