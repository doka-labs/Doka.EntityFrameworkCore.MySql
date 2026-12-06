namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    /// <summary>Verifies the changed parameters contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyChangedParametersAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);
        var minimum = 31;

        // Act
        var query = fixture
            .Context
            .Items

            // WHY: The test changes the captured value afterwards and runs the query again to observe the new value.
            // ReSharper disable once AccessToModifiedClosure
            .Where(item => item.Id >= minimum)
            .WithMaterializedSource(source => source.Select(item => item.Id))
            .OrderBy(id => id);

        var previous = await query.ToArrayAsync(cancellationToken);
        minimum = 32;
        fixture.Probe.Reset();

        var actual = await query.ToArrayAsync(cancellationToken);

        // Assert
        Assert.Equal([31, 32], previous);
        Assert.Equal([32], actual);
        Assert.Contains(32, fixture.Probe.ParameterValues);
        Assert.Equal(1, fixture.Probe.Count);
    }

    /// <summary>Verifies the repeated enumeration contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyRepeatedEnumerationAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);

        // Act
        var query = fixture
            .Context
            .Items
            .Where(item => item.Id == 1)
            .Select(_ => Guid.NewGuid())
            .WithMaterializedSource(source => source);

        var previous = await query.SingleAsync(cancellationToken);
        fixture.Probe.Reset();

        var actual = await query.SingleAsync(cancellationToken);

        // Assert
        Assert.NotEqual(Guid.Empty, actual);
        Assert.NotEqual(previous, actual);
        Assert.Equal(1, fixture.Probe.Count);
    }

    /// <summary>Verifies the compiled query contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyCompiledQueryAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);

        // Act
        var query = EF.CompileAsyncQuery<BindingContext, int, int>((context, minimum) => context
            .Items
            .Where(item => item.Id >= minimum)
            .WithMaterializedSource(source => source.Select(item => item.Id))
            .OrderBy(id => id));

        var actual = await ReadAsync(query(fixture.Context, 31), cancellationToken);

        // Assert
        Assert.Equal([31, 32], actual);
        Assert.Equal(1, fixture.Probe.Count);
    }

    /// <summary>Executes the read database scenario.</summary>
    /// <param name="source">The asynchronous query results to materialize.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<int[]> ReadAsync(
        IAsyncEnumerable<int> source,
        CancellationToken cancellationToken
    )
    {
        List<int> result = [];

        await foreach (var value in source.WithCancellation(cancellationToken))
        {
            result.Add(value);
        }

        return result.ToArray();
    }

    /// <summary>Verifies the entity tracking contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyEntityTrackingAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);

        // Act
        var query = fixture
            .Context
            .Items
            .Where(item => item.Id <= 2)
            .WithMaterializedSource(source => source.Join(
                source,
                left => left.Id,
                right => right.Id,
                (left, _) => left))
            .OrderBy(item => item.Id);

        var actual = await query.ToArrayAsync(cancellationToken);

        // Assert
        Assert.Equal([1, 2], actual.Select(item => item.Id));
        Assert.Equal(
            2,
            fixture
                .Context
                .ChangeTracker
                .Entries<BoundItem>()
                .Count());

        Assert.All(
            actual,
            item => Assert.Equal(
                EntityState.Unchanged,
                fixture.Context.Entry(item)
                    .State));

        Assert.Equal(1, fixture.Probe.Count);
    }

    /// <summary>Verifies the collection results contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyCollectionResultsAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);

        // Act
        var query = fixture
            .Context
            .Items
            .Where(item => item.Id <= 3)
            .WithMaterializedSource(source => source.Select(item => new CollectionResult
            {
                Id = item.Id,
                Children = item
                    .Children
                    .OrderBy(child => child.Id)
                    .Select(child => child.Name)
                    .ToArray(),
            }))
            .OrderBy(item => item.Id);

        var actual = await query.ToArrayAsync(cancellationToken);

        // Assert
        Assert.Equal([1, 2, 3], actual.Select(item => item.Id));
        Assert.Equal(["child-1", "child-1b"], actual[0].Children);
        Assert.Equal(["child-2"], actual[1].Children);
        Assert.Empty(actual[2].Children);
        Assert.Equal(1, fixture.Probe.Count);
    }

    /// <summary>Verifies the cancellation contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyCancellationAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);
        var interceptor = new CommandCancellationProbeInterceptor();
        await using var context = CreateContext(target, interceptor);
        using var cancellation = new CancellationTokenSource();

        // Act
        var query = context.Items.WithMaterializedSource(source => source.Where(item => item.Id <= 2));

        var exception =
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => query.ToArrayAsync(cancellation.Token));

        // Assert
        Assert.Equal(cancellation.Token, exception.CancellationToken);
        Assert.Equal(cancellation.Token, interceptor.ReceivedCancellationToken);
        Assert.Equal(1, interceptor.InvocationCount);
    }

    /// <summary>Verifies the construction contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyConstructionAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);

        // Act
        var query = fixture
            .Context
            .Items
            .Where(item => item.Id <= 2)
            .WithMaterializedSource(source => source.Join(
                source,
                left => left.Id,
                right => right.Id,
                (left, _) => left))
            .ToQueryString();

        // Assert
        Assert.Contains("WITH RECURSIVE", query, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, fixture.Probe.Count);
        Assert.Empty(fixture.Context.ChangeTracker.Entries());
    }

    /// <summary>Verifies the client projection rejected contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyClientProjectionRejectedAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);

        // Act
        var query = fixture
            .Context
            .Items
            .Select(item => ClientOnlyProjection(item.Name))
            .WithMaterializedSource(source => source);

        await Assert.ThrowsAsync<InvalidOperationException>(() => query.ToArrayAsync(cancellationToken));

        // Assert
        Assert.Equal(0, fixture.Probe.Count);
    }

    private static string ClientOnlyProjection(
        string value
    ) => $"client:{value}";

    /// <summary>Verifies the collection source rejected contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyCollectionSourceRejectedAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);

        // Act
        var query = fixture
            .Context
            .Items
            .Select(item => new CollectionResult
            {
                Id = item.Id,
                Children = item
                    .Children
                    .Select(child => child.Name)
                    .ToArray(),
            })
            .WithMaterializedSource(source => source.Select(item => item.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(() => query.ToArrayAsync(cancellationToken));

        // Assert
        Assert.Equal(0, fixture.Probe.Count);
    }

    /// <summary>Verifies the foreign context rejected contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyForeignContextRejectedAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);
        var foreignProbe = new BindingCommandProbe();
        await using var foreign = CreateContext(target, foreignProbe);

        // Act
        var query = fixture.Context.Items.WithMaterializedSource(source => source.Join(

            // WHY: This expression is built and evaluated inside the method, before the using scope of the
            // captured resource ends.
            // ReSharper disable once AccessToDisposedClosure
            foreign.Items,
            local => local.Id,
            remote => remote.Id,
            (local, _) => local.Id));

        await Assert.ThrowsAsync<InvalidOperationException>(() => query.ToArrayAsync(cancellationToken));

        // Assert
        Assert.Equal(0, fixture.Probe.Count);
        Assert.Equal(0, foreignProbe.Count);
    }
}
