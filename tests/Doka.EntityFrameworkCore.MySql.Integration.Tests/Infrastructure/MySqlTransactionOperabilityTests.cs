using IsolationLevel = System.Data.IsolationLevel;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies the transaction-operability live baseline against representative live targets.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "DriverContract")]
public sealed class MySqlTransactionOperabilityTests
{
    private const string TransactionTableName = "Phase3TransactionEntities";

    /// <summary>Reports ambient-transaction rollback independently per selected engine.</summary>
    public static TheoryData<string> RollbackTargets => CreateRollbackTargets();

    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>
    /// Verifies that rolling back to a savepoint preserves the pre-savepoint state.
    /// </summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Savepoints_preserve_the_pre_savepoint_state(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        return VerifySavepointsPreserveStateAsync(
            target,
            IntegrationTestEnvironment.GetServerVersion(target),
            CancellationToken.None);
    }

    /// <summary>
    /// Verifies that retry-enabled execution strategies reject user-managed transactions outside the explicit
    /// retry boundary.
    /// </summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Retrying_execution_strategy_rejects_user_managed_transactions_outside_the_retry_boundary(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        return VerifyUserManagedTransactionsAreRejectedAsync(
            target,
            IntegrationTestEnvironment.GetServerVersion(target),
            CancellationToken.None);
    }

    /// <summary>
    /// Verifies that the documented verify-succeeded execution-strategy pattern runs successfully.
    /// </summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Execute_in_transaction_async_supports_the_verify_succeeded_pattern(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        return VerifySucceededPatternAsync(
            target,
            IntegrationTestEnvironment.GetServerVersion(target),
            CancellationToken.None);
    }

    /// <summary>
    /// Verifies that the supported async ambient transaction path commits successfully when completed.
    /// </summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Transaction_scope_async_flow_commits_when_completed(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        return VerifyTransactionScopeAsyncFlowAsync(
            target,
            IntegrationTestEnvironment.GetServerVersion(target),
            complete: true,
            cancellationToken: CancellationToken.None);
    }

    /// <summary>Verifies ambient transaction rollback on every selected engine.</summary>
    [Theory]
    [MemberData(nameof(RollbackTargets))]
    public Task Transaction_scope_async_flow_rolls_back_when_not_completed(
        string targetName
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);

        return VerifyTransactionScopeAsyncFlowAsync(
            target,
            IntegrationTestEnvironment.GetServerVersion(target),
            complete: false,
            cancellationToken: CancellationToken.None);
    }

    private static TheoryData<string> CreateRollbackTargets()
    {
        var cases = new TheoryData<string>();

        // WHY: Public xUnit theory methods cannot expose the internal target enum.
        foreach (var target in IntegrationTestEnvironment.GetSelectedTargets())
        {
            cases.Add(target.ToString());
        }

        return cases;
    }

    private static async Task VerifySavepointsPreserveStateAsync(
        IntegrationDatabaseTarget target,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);

        await ResetDatabaseObjectsAsync(connectionString, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await using var context = new TransactionOperabilityContext(CreateOptions(connectionString, serverVersion));
            var strategy = context.Database.CreateExecutionStrategy();
            var supportsSavepoints = false;

            // Act
            // WHY: Both writes and rollback belong to one transaction; the final
            // state proves the savepoint preserved only the earlier write.
            await strategy
                .ExecuteAsync(
                    async executionCancellationToken =>
                    {
                        // WHY: This expression is built and evaluated inside the method, before the using scope of the
                        // captured resource ends.
                        // ReSharper disable once AccessToDisposedClosure
                        await using var transaction = await context
                            .Database
                            .BeginTransactionAsync(executionCancellationToken)
                            .ConfigureAwait(false);

                        supportsSavepoints = transaction.SupportsSavepoints;

                        // WHY: This expression is built and evaluated inside the method, before the using scope of the
                        // captured resource ends.
                        // ReSharper disable once AccessToDisposedClosure
                        context.Entities.Add(
                            new TransactionEntity
                            {
                                Name = "before-savepoint",
                            });

                        // WHY: This expression is built and evaluated inside the method, before the using scope of the
                        // captured resource ends.
                        // ReSharper disable once AccessToDisposedClosure
                        await context
                            .SaveChangesAsync(executionCancellationToken)
                            .ConfigureAwait(false);

                        await transaction
                            .CreateSavepointAsync(
                                "before-second-insert",
                                executionCancellationToken)
                            .ConfigureAwait(false);

                        // WHY: This expression is built and evaluated inside the method, before the using scope of the
                        // captured resource ends.
                        // ReSharper disable once AccessToDisposedClosure
                        context.Entities.Add(
                            new TransactionEntity
                            {
                                Name = "after-savepoint",
                            });

                        // WHY: This expression is built and evaluated inside the method, before the using scope of the
                        // captured resource ends.
                        // ReSharper disable once AccessToDisposedClosure
                        await context
                            .SaveChangesAsync(executionCancellationToken)
                            .ConfigureAwait(false);

                        await transaction
                            .RollbackToSavepointAsync(
                                "before-second-insert",
                                executionCancellationToken)
                            .ConfigureAwait(false);

                        await transaction
                            .CommitAsync(executionCancellationToken)
                            .ConfigureAwait(false);
                    },
                    cancellationToken)
                .ConfigureAwait(false);

            await using var verificationContext = new TransactionOperabilityContext(
                CreateOptions(connectionString, serverVersion));

            var names = await verificationContext
                .Entities
                .OrderBy(entity => entity.Id)
                .Select(entity => entity.Name)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            // Assert
            Assert.True(supportsSavepoints);

            var persistedName = Assert.Single(names);

            Assert.Equal("before-savepoint", persistedName);
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await ResetDatabaseObjectsAsync(connectionString, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyUserManagedTransactionsAreRejectedAsync(
        IntegrationDatabaseTarget target,
        MySqlServerVersion serverVersion,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);

        await using var context = new TransactionOperabilityContext(CreateOptions(connectionString, serverVersion));
        await using var transaction = await context
            .Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        var strategy = context.Database.CreateExecutionStrategy();

        // Act
        var caught = await Record
            .ExceptionAsync(() => strategy.ExecuteAsync(
                async executionCancellationToken =>
                {
                    // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
                    // ReSharper disable once AccessToDisposedClosure
                    await context
                        .Database
                        .ExecuteSqlRawAsync("SELECT 1", executionCancellationToken)
                        .ConfigureAwait(false);

                    return 1;
                },
                cancellationToken))
            .ConfigureAwait(false);

        // Assert
        var exception = Assert.IsType<InvalidOperationException>(caught);

        Assert.Contains("does not support user-initiated transactions", exception.Message, StringComparison.Ordinal);
    }

    private static async Task VerifySucceededPatternAsync(
        IntegrationDatabaseTarget target,
        MySqlServerVersion serverVersion,
        CancellationToken callerCancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);

        await ResetDatabaseObjectsAsync(connectionString, callerCancellationToken)
            .ConfigureAwait(false);

        try
        {
            await using var context = new TransactionOperabilityContext(CreateOptions(connectionString, serverVersion));

            var strategy = context.Database.CreateExecutionStrategy();

            // Act
            await strategy
                .ExecuteInTransactionAsync(
                    async cancellationToken =>
                    {
                        // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
                        // ReSharper disable once AccessToDisposedClosure
                        context.Entities.Add(
                            new TransactionEntity
                            {
                                Name = "verify-succeeded",
                            });

                        // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
                        // ReSharper disable once AccessToDisposedClosure
                        await context
                            .SaveChangesAsync(cancellationToken)
                            .ConfigureAwait(false);
                    },

                    // WHY: The awaited Record.ExceptionAsync completes this callback before the captured resource is disposed.
                    // ReSharper disable once AccessToDisposedClosure
                    async cancellationToken => await context
                        .Entities
                        .AnyAsync(entity => entity.Name == "verify-succeeded", cancellationToken)
                        .ConfigureAwait(false),
                    IsolationLevel.ReadCommitted,
                    callerCancellationToken)
                .ConfigureAwait(false);

            context.ChangeTracker.Clear();

            // Assert
            Assert.True(
                await context
                    .Entities
                    .AnyAsync(
                        entity => entity.Name == "verify-succeeded",
                        callerCancellationToken)
                    .ConfigureAwait(false));
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await ResetDatabaseObjectsAsync(connectionString, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static async Task VerifyTransactionScopeAsyncFlowAsync(
        IntegrationDatabaseTarget target,
        MySqlServerVersion serverVersion,
        bool complete,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var baseConnectionString = IntegrationTestEnvironment.GetConnectionString(target);
        var connectionString = new MySqlConnectionStringBuilder(baseConnectionString)
        {
            AutoEnlist = true,
        }.ConnectionString;

        await ResetDatabaseObjectsAsync(connectionString, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            // Act
            // WHY: Scope completion and the independent readback form one
            // commit-or-rollback lifecycle for the same ambient transaction.
            await using (var context =
                new TransactionOperabilityContext(CreateOptions(connectionString, serverVersion)))
            {
                var strategy = context.Database.CreateExecutionStrategy();

                await strategy
                    .ExecuteAsync(
                        async executionCancellationToken =>
                        {
                            using var scope = new TransactionScope(
                                TransactionScopeAsyncFlowOption.Enabled);

                            // WHY: This expression is built and evaluated inside the method, before the using scope of the
                            // captured resource ends.
                            // ReSharper disable once AccessToDisposedClosure
                            context.Entities.Add(
                                new TransactionEntity
                                {
                                    Name = "ambient-transaction",
                                });

                            // WHY: This expression is built and evaluated inside the method, before the using scope of the
                            // captured resource ends.
                            // ReSharper disable once AccessToDisposedClosure
                            await context
                                .SaveChangesAsync(executionCancellationToken)
                                .ConfigureAwait(false);

                            if (complete)
                            {
                                scope.Complete();
                            }
                        },
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            await using var verificationContext = new TransactionOperabilityContext(
                CreateOptions(connectionString, serverVersion));

            // Assert
            Assert.Equal(
                complete,
                await verificationContext
                    .Entities
                    .AnyAsync(entity => entity.Name == "ambient-transaction", cancellationToken)
                    .ConfigureAwait(false));
        }
        finally
        {
            // WHY: Cleanup must finish even when the operation is canceled.
            await ResetDatabaseObjectsAsync(connectionString, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static DbContextOptions<TransactionOperabilityContext> CreateOptions(
        string connectionString,
        MySqlServerVersion serverVersion
    )
    {
        var builder = IntegrationTestDbContextOptions.Create<TransactionOperabilityContext>();

        builder.UseMySql(
            connectionString,
            serverVersion,
            options => options.EnableRetryOnFailure(maxRetryCount: 2, maxRetryDelay: TimeSpan.FromMilliseconds(1)));

        return builder.Options;
    }

    private static async Task ResetDatabaseObjectsAsync(
        string connectionString,
        CancellationToken cancellationToken
    )
    {
        await IntegrationDatabaseUtilities
            .EnsureDatabaseExistsAsync(connectionString, cancellationToken)
            .ConfigureAwait(false);

        await using var connection = new MySqlConnection(connectionString);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            DROP TABLE IF EXISTS `{TransactionTableName}`;
            CREATE TABLE `{TransactionTableName}` (
                `Id` int NOT NULL AUTO_INCREMENT,
                `Name` longtext NOT NULL,
                CONSTRAINT `PK_{TransactionTableName}` PRIMARY KEY (`Id`)
            ) CHARACTER SET utf8mb4;
            """;

        await command
            .ExecuteNonQueryAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private sealed class TransactionOperabilityContext : DbContext
    {
        public TransactionOperabilityContext(
            DbContextOptions<TransactionOperabilityContext> options
        ) : base(options) { }

        public DbSet<TransactionEntity> Entities => Set<TransactionEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TransactionEntity>(entity =>
            {
                entity.ToTable(TransactionTableName);
                entity.HasKey(candidate => candidate.Id);
                entity.Property(candidate => candidate.Name);
            });
        }
    }

    private sealed class TransactionEntity
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }
}
