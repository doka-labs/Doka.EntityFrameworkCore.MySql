namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlMaterializedSourceIntegrationTests
{
    /// <summary>Verifies source metadata and navigation shaping with a supplied runtime model.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task VerifySuppliedRuntimeModelPreservesSourceMetadataAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var fixture = await CreateFixtureAsync(target, cancellationToken);
        var probe = new BindingCommandProbe();
        var connectionString = fixture.Context.Database.GetConnectionString()
            ?? throw new InvalidOperationException("The populated fixture must provide a connection string.");

        // WHY: Calling the target connection helper from this new file would select
        // another isolated schema instead of the fixture's populated database.
        var options = IntegrationTestDbContextOptions
            .Create<BindingContext>()
            .UseMySql(
                connectionString,
                IntegrationTestEnvironment.GetServerVersion(target))
            .UseModel(fixture.Context.Model)
            .AddInterceptors(probe)
            .Options;

        await using var context = new BindingContext(options);
        var maximum = 2;

        // Act
        var query = context
            .Items
            .Where(item => item.Id <= maximum)
            .WithMaterializedSource(source => source.Select(item => new RuntimeModelRow
            {
                Id = item.Id,
                Token = item.Token,
                OptionalScore = item.OptionalScore,
                Code = item.Code,
                Children = item
                    .Children
                    .OrderBy(child => child.Id)
                    .Select(child => child.Name)
                    .ToArray(),
            }))
            .OrderBy(row => row.Id);

        var commandsDuringConstruction = probe.Count;

        var actual = await query.ToArrayAsync(cancellationToken);

        // Assert
        Assert.Same(fixture.Context.Model, context.Model);
        Assert.Equal([1, 2], actual.Select(row => row.Id));
        Assert.Equal([s_binaryToken, Guid.Empty], actual.Select(row => row.Token));
        Assert.Equal(new int?[] { null, 2 }, actual.Select(row => row.OptionalScore));
        Assert.Equal(["code-1", "code-2"], actual.Select(row => row.Code.Value));
        Assert.Equal(["child-1", "child-1b"], actual[0].Children);
        Assert.Equal(["child-2"], actual[1].Children);
        Assert.Contains(maximum, probe.ParameterValues);
        Assert.Equal(0, commandsDuringConstruction);
        Assert.Equal(1, probe.Count);
    }

    private sealed class RuntimeModelRow
    {
        public int Id { get; init; }

        public Guid Token { get; init; }

        public int? OptionalScore { get; init; }

        public BoundCode Code { get; init; } = new(string.Empty);

        public string[] Children { get; init; } = [];
    }
}
