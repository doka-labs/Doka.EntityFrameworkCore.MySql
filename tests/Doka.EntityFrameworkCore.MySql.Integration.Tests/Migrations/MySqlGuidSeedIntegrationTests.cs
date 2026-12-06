namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Executes provider-generated mixed-format Guid seed operations and their
/// relationship constraints against every supported server.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "MigrationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed class MySqlGuidSeedIntegrationTests
{
    private static readonly Guid s_firstPrincipalId = new("bf1da273-beed-4197-ab57-4cf8395244d4");
    private static readonly Guid s_secondPrincipalId = new("a5e91c65-450d-47fa-9683-b6471d3df651");

    /// <summary>
    /// Verifies my sql84 executes Guid seed relationships.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task MySql84_executes_guid_seed_relationships() => VerifyGuidSeedRelationshipsAsync(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    /// <summary>
    /// Verifies my sql97 executes Guid seed relationships.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task MySql97_executes_guid_seed_relationships() => VerifyGuidSeedRelationshipsAsync(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    /// <summary>
    /// Verifies maria db1011 executes Guid seed relationships.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task MariaDb1011_executes_guid_seed_relationships() => VerifyGuidSeedRelationshipsAsync(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    /// <summary>
    /// Verifies maria db114 executes Guid seed relationships.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task MariaDb114_executes_guid_seed_relationships() => VerifyGuidSeedRelationshipsAsync(
        IntegrationDatabaseTarget.MariaDb114,
        CancellationToken.None);

    /// <summary>
    /// Verifies maria db118 executes Guid seed relationships.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task MariaDb118_executes_guid_seed_relationships() => VerifyGuidSeedRelationshipsAsync(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    /// <summary>
    /// Verifies maria db123 executes Guid seed relationships.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task MariaDb123_executes_guid_seed_relationships() => VerifyGuidSeedRelationshipsAsync(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    /// <summary>
    /// Verifies guid seed relationships for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="target">The database target used by the test.</param>
    private static async Task VerifyGuidSeedRelationshipsAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = new MySqlConnectionStringBuilder(
            IntegrationTestEnvironment.GetConnectionString(target))
        {
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
            Pooling = false,
        }.ConnectionString;

        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);

        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await CleanupAsync(connection, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await using var context = new GuidSeedIntegrationContext(
                IntegrationTestDbContextOptions
                    .Create<GuidSeedIntegrationContext>()
                    .UseMySql(
                        connection,
                        serverVersion,
                        options => options.DefaultGuidFormat(MySqlGuidFormat.Char36))
                    .Options);

            // Act
            var model = context.GetService<IDesignTimeModel>()
                .Model;

            var operations = context
                .GetService<IMigrationsModelDiffer>()
                .GetDifferences(null, model.GetRelationalModel());

            var generator = context.GetService<IMigrationsSqlGenerator>();
            var relationalConnection = context.GetService<IRelationalConnection>();

            foreach (var command in generator.Generate(operations, model))
            {
                _ = await command
                    .ExecuteNonQueryAsync(relationalConnection, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }

            context.ChangeTracker.Clear();
            var first = await context
                .Set<GuidSeedIntegrationPrincipal>()
                .Include(principal => principal.RequiredDependents)
                .Include(principal => principal.OptionalDependents)
                .SingleAsync(principal => principal.Id == s_firstPrincipalId, cancellationToken)
                .ConfigureAwait(false);

            var second = await context
                .Set<GuidSeedIntegrationPrincipal>()
                .Include(principal => principal.RequiredDependents)
                .Include(principal => principal.OptionalDependents)
                .SingleAsync(principal => principal.Id == s_secondPrincipalId, cancellationToken)
                .ConfigureAwait(false);

            var physicalStorage = await ReadPhysicalGuidStorageAsync(connection, cancellationToken)
                .ConfigureAwait(false);

            int deletedRows;

            await using (var delete = connection.CreateCommand())
            {
                delete.CommandText = $"DELETE FROM `{GuidSeedIntegrationContract.PrincipalTable}` WHERE `Id` = @id;";
                delete.Parameters.AddWithValue("@id", s_firstPrincipalId.ToString("D", CultureInfo.InvariantCulture));
                deletedRows = await delete
                    .ExecuteNonQueryAsync(cancellationToken)
                    .ConfigureAwait(false);
            }

            context.ChangeTracker.Clear();
            var dependentRemains = await context
                .Set<GuidSeedIntegrationDependent>()
                .AnyAsync(dependent => dependent.PrincipalId == s_firstPrincipalId, cancellationToken)
                .ConfigureAwait(false);

            // Assert
            Assert.Single(first.RequiredDependents);
            Assert.Same(
                first,
                first.RequiredDependents.Single()
                    .Principal);

            Assert.Empty(first.OptionalDependents);
            Assert.Single(second.RequiredDependents);
            Assert.Single(second.OptionalDependents);
            Assert.Same(
                second,
                second.OptionalDependents.Single()
                    .OptionalPrincipal);

            Assert.Null(
                second.RequiredDependents.Single()
                    .OptionalPrincipalId);

            Assert.Equal(
                [
                    s_secondPrincipalId.ToString("D", CultureInfo.InvariantCulture),
                    s_firstPrincipalId.ToString("D", CultureInfo.InvariantCulture),
                ],
                physicalStorage
                    .Ids
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .ToArray());

            Assert.All(physicalStorage.BinaryLengths, length => Assert.Equal(16, length));
            Assert.Equal(1, physicalStorage.NullCount);
            Assert.Equal(1, deletedRows);
            Assert.False(dependentRemains);
        }
        finally
        {
            await CleanupAsync(connection, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Captures physical Guid values before the lifecycle test deletes its principal row.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    private static async Task<(IReadOnlyList<string> Ids, IReadOnlyList<int> BinaryLengths, int NullCount)>
        ReadPhysicalGuidStorageAsync(
            MySqlConnection connection,
            CancellationToken cancellationToken
        )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT LOWER(`Id`), OCTET_LENGTH(`Binary16`), `OptionalChar36` IS NULL "
            + $"FROM `{GuidSeedIntegrationContract.PrincipalTable}` ORDER BY `Name`;";

        await using var reader = await command
            .ExecuteReaderAsync(cancellationToken)
            .ConfigureAwait(false);

        List<string> observedIds = [];
        List<int> binaryLengths = [];
        var nullCount = 0;
        while (await reader
            .ReadAsync(cancellationToken)
            .ConfigureAwait(false))
        {
            observedIds.Add(reader.GetString(0));
            binaryLengths.Add(reader.GetInt32(1));
            nullCount += reader.GetBoolean(2)
                ? 1
                : 0;
        }

        return (observedIds, binaryLengths, nullCount);
    }

    /// <summary>
    /// Removes the test objects while observing the supplied token.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="connection">The open database connection.</param>
    private static async Task CleanupAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP TABLE IF EXISTS `{GuidSeedIntegrationContract.DependentTable}`; "
            + $"DROP TABLE IF EXISTS `{GuidSeedIntegrationContract.PrincipalTable}`;";

        _ = await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
