namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class TemporalTableIntegrationTests
{
    private static async Task VerifyRollbackAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var temporalContext = schema.TemporalContext;
        await using var verificationContext = CreateTemporalContext(schema.Target);

        // Act
        // WHY: Both versions are written and rolled back inside one transaction;
        // the readback observes the effect of exactly that transaction.
        await using (var transaction = await temporalContext.Database.BeginTransactionAsync(
            cancellationToken: cancellationToken))
        {
            var item = new TemporalItem { Name = "rolled-back-version-1" };

            temporalContext.Items.Add(item);
            await temporalContext.SaveChangesAsync(cancellationToken: cancellationToken);

            item.Name = "rolled-back-version-2";
            await temporalContext.SaveChangesAsync(cancellationToken: cancellationToken);
            await transaction.RollbackAsync(cancellationToken: cancellationToken);
        }

        var currentItems = await verificationContext.Items.ToListAsync(cancellationToken: cancellationToken);
        var allVersions = await verificationContext
            .Items
            .TemporalAll()
            .ToListAsync(cancellationToken: cancellationToken);

        // Assert
        Assert.Empty(currentItems);
        Assert.Empty(allVersions);
    }

    private static async Task VerifyConcurrencyConflictAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        schema.TemporalContext.Items.Add(new TemporalItem { Name = "original" });
        await schema.TemporalContext.SaveChangesAsync(cancellationToken: cancellationToken);

        await using var winnerContext = CreateTemporalContext(schema.Target);
        await using var staleContext = CreateTemporalContext(schema.Target);
        await using var verificationContext = CreateTemporalContext(schema.Target);
        var winner = await winnerContext.Items.SingleAsync(cancellationToken: cancellationToken);
        var stale = await staleContext.Items.SingleAsync(cancellationToken: cancellationToken);

        await Task.Delay(TimeSpan.FromMilliseconds(25), cancellationToken: cancellationToken);

        // Act
        // WHY: The winning and the stale update form one conflict; the stale
        // write is only stale because the winning write precedes it.
        winner.Name = "winner";
        await winnerContext.SaveChangesAsync(cancellationToken: cancellationToken);

        stale.Name = "stale";
        var failure = await Record.ExceptionAsync(() =>
            staleContext.SaveChangesAsync(cancellationToken: cancellationToken));

        var currentNames = await verificationContext
            .Items
            .Select(item => item.Name)
            .ToListAsync(cancellationToken: cancellationToken);

        var allNames = await ReadNamesAsync(verificationContext.Items.TemporalAll(), cancellationToken);

        // Assert
        Assert.IsType<DbUpdateConcurrencyException>(failure);
        Assert.Equal(["winner"], currentNames);
        Assert.Equal(["original", "winner"], allNames);
    }

    private static async Task VerifySessionStateAsync(
        TemporalSchema schema,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var initialSessionState = await ReadSessionStateAsync(schema.Connection, schema.Target, cancellationToken);

        // Act
        // WHY: Native MariaDB transitions require a temporary session variable.
        // The provider scopes it to each DDL statement, so every migration of the
        // create, transition and drop paths must leave caller-owned state unchanged.
        await MigrateAsync(schema, schema.EmptyContext, schema.TemporalContext, cancellationToken);
        await MigrateAsync(schema, schema.TemporalContext, schema.EmptyContext, cancellationToken);
        await MigrateAsync(schema, schema.EmptyContext, schema.NonTemporalContext, cancellationToken);
        await MigrateAsync(schema, schema.NonTemporalContext, schema.TemporalContext, cancellationToken);
        await MigrateAsync(schema, schema.TemporalContext, schema.NonTemporalContext, cancellationToken);
        await MigrateAsync(schema, schema.NonTemporalContext, schema.EmptyContext, cancellationToken);
        var finalSessionState = await ReadSessionStateAsync(schema.Connection, schema.Target, cancellationToken);

        // Assert
        Assert.Equal(initialSessionState, finalSessionState);
    }

    /// <summary>Reads the session state from the current database.</summary>
    /// <param name="connection">The open connection used for schema commands and readback.</param>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task<TemporalSessionState> ReadSessionStateAsync(
        MySqlConnection connection,
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        var sqlMode = Convert.ToString(
                await ExecuteScalarAsync(connection, "SELECT @@SESSION.sql_mode;", cancellationToken),
                CultureInfo.InvariantCulture)
            ?? "";

        var alterHistoryMode = IsMySql(target)
            ? null
            : Convert.ToString(
                await ExecuteScalarAsync(
                    connection,
                    "SELECT @@SESSION.system_versioning_alter_history;",
                    cancellationToken),
                CultureInfo.InvariantCulture);

        return new TemporalSessionState(sqlMode, alterHistoryMode);
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed record TemporalSessionState(
        string SqlMode,
        string? SystemVersioningAlterHistory
    );
}
