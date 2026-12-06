namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class TemporalTableIntegrationTests
{
    /// <summary>Executes the write versions database scenario.</summary>
    /// <param name="context">The context used to persist the successive temporal versions.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task WriteVersionsAsync(
        TemporalContext context,
        CancellationToken cancellationToken
    )
    {
        var item = new TemporalItem { Name = "version-1" };

        context.Items.Add(item);
        await context.SaveChangesAsync(cancellationToken: cancellationToken);

        await Task.Delay(TimeSpan.FromMilliseconds(25), cancellationToken: cancellationToken);

        item.Name = "version-2";
        await context.SaveChangesAsync(cancellationToken: cancellationToken);

        await Task.Delay(TimeSpan.FromMilliseconds(25), cancellationToken: cancellationToken);

        context.Items.Remove(item);
        await context.SaveChangesAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Verifies the temporal queries contract against the live database.</summary>
    /// <param name="schema">The migrated temporal schema the versions are written to.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyTemporalQueriesAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await WriteVersionsAsync(schema.TemporalContext, cancellationToken);
        await using var context = CreateTemporalContext(schema.Target);
        var expectedVersions = new[] { "version-1", "version-2" };

        // Act
        var versions = await context
            .Items
            .TemporalAll()
            .Select(item => new
            {
                item.Name,
                ValidFrom = EF.Property<DateTime>(item, PeriodStartColumnName),
                ValidTo = EF.Property<DateTime>(item, PeriodEndColumnName),
            })
            .OrderBy(version => version.ValidFrom)
            .ToListAsync(cancellationToken: cancellationToken);

        var firstFrom = AsUtc(versions[0].ValidFrom);
        var firstTo = AsUtc(versions[0].ValidTo);
        var secondFrom = AsUtc(versions[1].ValidFrom);
        var secondTo = AsUtc(versions[1].ValidTo);
        var firstBoundary = await ReadNamesAsync(context.Items.TemporalAsOf(firstFrom), cancellationToken);
        var firstMidpoint = await ReadNamesAsync(
            context.Items.TemporalAsOf(GetMidpoint(firstFrom, firstTo)),
            cancellationToken);

        var secondBoundary = await ReadNamesAsync(context.Items.TemporalAsOf(firstTo), cancellationToken);
        var secondMidpoint = await ReadNamesAsync(
            context.Items.TemporalAsOf(GetMidpoint(secondFrom, secondTo)),
            cancellationToken);

        var afterDeletion = await ReadNamesAsync(context.Items.TemporalAsOf(secondTo), cancellationToken);
        var emptyRange = await ReadNamesAsync(context.Items.TemporalFromTo(firstFrom, firstFrom), cancellationToken);
        var firstRange = await ReadNamesAsync(context.Items.TemporalFromTo(firstFrom, firstTo), cancellationToken);
        var secondRange = await ReadNamesAsync(context.Items.TemporalFromTo(firstTo, secondTo), cancellationToken);
        var entireRange = await ReadNamesAsync(context.Items.TemporalFromTo(firstFrom, secondTo), cancellationToken);
        var inclusiveFirstBoundary = await ReadNamesAsync(
            context.Items.TemporalBetween(firstFrom, firstFrom),
            cancellationToken);

        var inclusiveSecondRange = await ReadNamesAsync(
            context.Items.TemporalBetween(firstTo, secondTo),
            cancellationToken);

        var inclusiveEntireRange = await ReadNamesAsync(
            context.Items.TemporalBetween(firstFrom, secondTo),
            cancellationToken);

        var containedFirstRange = await ReadNamesAsync(
            context.Items.TemporalContainedIn(firstFrom, firstTo),
            cancellationToken);

        var containedSecondRange = await ReadNamesAsync(
            context.Items.TemporalContainedIn(secondFrom, secondTo),
            cancellationToken);

        var containedEntireRange = await ReadNamesAsync(
            context.Items.TemporalContainedIn(firstFrom, secondTo),
            cancellationToken);

        var allVersions = await ReadNamesAsync(context.Items.TemporalAll(), cancellationToken);
        var versionCount = await context
            .Items
            .TemporalAll()
            .CountAsync(cancellationToken: cancellationToken);

        var secondVersionExists = await context
            .Items
            .TemporalAll()
            .AnyAsync(
                item => item.Name == "version-2",
                cancellationToken: cancellationToken);

        var currentItems = await context.Items.ToListAsync(cancellationToken: cancellationToken);

        // Assert
        Assert.Collection(
            versions,
            version => Assert.Equal("version-1", version.Name),
            version => Assert.Equal("version-2", version.Name));

        Assert.True(firstFrom < firstTo);
        Assert.Equal(firstTo, secondFrom);
        Assert.True(secondFrom < secondTo);

        Assert.Equal(["version-1"], firstBoundary);
        Assert.Equal(["version-1"], firstMidpoint);
        Assert.Equal(["version-2"], secondBoundary);
        Assert.Equal(["version-2"], secondMidpoint);
        Assert.Empty(afterDeletion);
        Assert.Empty(emptyRange);
        Assert.Equal(["version-1"], firstRange);
        Assert.Equal(["version-2"], secondRange);
        Assert.Equal(expectedVersions, entireRange);
        Assert.Equal(["version-1"], inclusiveFirstBoundary);
        Assert.Equal(["version-2"], inclusiveSecondRange);
        Assert.Equal(expectedVersions, inclusiveEntireRange);
        Assert.Equal(["version-1"], containedFirstRange);
        Assert.Equal(["version-2"], containedSecondRange);
        Assert.Equal(expectedVersions, containedEntireRange);
        Assert.Equal(expectedVersions, allVersions);
        Assert.Equal(2, versionCount);
        Assert.True(secondVersionExists);
        Assert.Empty(currentItems);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    /// <summary>Verifies the cancellation contract against the live database.</summary>
    /// <param name="schema">The migrated temporal schema the query runs against.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifyCancellationContractAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var interceptor = new CommandCancellationProbeInterceptor();

        await using var context = CreateTemporalContext(schema.Target, interceptor);

        // WHY: Keep the deliberate probe token distinct while honoring cancellation from its caller.
        using var cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var probeCancellationToken = cancellationSource.Token;

        // Act
        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => context
            .Items
            .TemporalAll()
            .CountAsync(probeCancellationToken));

        // Assert
        Assert.Equal(probeCancellationToken, exception.CancellationToken);
        Assert.Equal(probeCancellationToken, interceptor.ReceivedCancellationToken);
        Assert.Equal(1, interceptor.InvocationCount);
    }

    /// <summary>Reads the names from the current database.</summary>
    /// <param name="query">The temporal query whose ordered names are materialized.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static Task<List<string>> ReadNamesAsync(
        IQueryable<TemporalItem> query,
        CancellationToken cancellationToken
    )
    {
        return query
            .OrderBy(item => item.Name)
            .Select(item => item.Name)
            .ToListAsync(cancellationToken: cancellationToken);
    }

    private static DateTime AsUtc(
        DateTime value
    ) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime GetMidpoint(
        DateTime from,
        DateTime to
    ) => new(from.Ticks + (to.Ticks - from.Ticks) / 2, DateTimeKind.Utc);
}
