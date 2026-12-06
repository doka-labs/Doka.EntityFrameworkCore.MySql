namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

/// <summary>
/// Activates an upstream flaky-test skip after the complete provider matrix proved
/// deterministic SaveChanges behavior.
/// </summary>
public sealed partial class AdHocMiscellaneousQueryMySqlTest
{
    [Fact]
    public override Task SaveChangesAsync_accepts_changes_with_ConfigureAwait_true()
        => base.SaveChangesAsync_accepts_changes_with_ConfigureAwait_true();

    /// <inheritdoc />
    [Fact]
    [SpecEngineLimitationFact(
        "MDB-CORRELATED-DERIVED-TABLE",
        "mariadb114",
        "mariadb118")]
    public override async Task Correlated_SelectMany_DefaultIfEmpty_whole_object()
    {
        // Arrange
        var contextFactory = await InitializeNonSharedTest<Context30915>(seed: Seed30915);
        await using var context = contextFactory.CreateDbContext();

        var query = from status in context.Statuses

            // WHY: This expression is built and evaluated inside the method, before the using scope of the
            // captured resource ends.
            // ReSharper disable once AccessToDisposedClosure
            from countInfo in context
                .Requests
                .Where(request => request.PickupStatusId == status.PickupStatusId)
                .GroupBy(
                    request => request.PickupStatusId,
                    (key, requests) => new
                    {
                        pickupStatusId = key,
                        Count = requests.Count(),
                    })
                .DefaultIfEmpty()
            orderby status.PickupStatusId
            select new
            {
                status.PickupStatusId,
                countInfo,
            };

        // Act
        var result = await query.ToListAsync(CancellationToken.None);

        // Assert
        Assert.Equal(3, result.Count);
        Assert.Equal(1, result[0].PickupStatusId);
        Assert.NotNull(result[0].countInfo);
        Assert.Equal(1, result[0].countInfo.pickupStatusId);
        Assert.Equal(2, result[0].countInfo.Count);
        Assert.Equal(2, result[1].PickupStatusId);
        Assert.Null(result[1].countInfo);
        Assert.Equal(3, result[2].PickupStatusId);
        Assert.NotNull(result[2].countInfo);
        Assert.Equal(3, result[2].countInfo.pickupStatusId);
        Assert.Equal(1, result[2].countInfo.Count);
    }
}
