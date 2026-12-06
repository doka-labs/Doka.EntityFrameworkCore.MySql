namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Verifies the ordinary collection translation used by relationship queries
/// on every supported database engine.
/// </summary>
[IntegrationDatabaseTest]
public sealed class MySqlCollectionDefaultIntegrationTests
{
    private const string ApprovalTableName = "IntCollectionDefaultApprovals";
    private const string ResponseTableName = "IntCollectionDefaultResponses";

    /// <summary>
    /// Verifies the default query shape and split include on MySQL 8.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task MySql84_preserves_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(IntegrationDatabaseTarget.MySql84, CancellationToken.None);

    /// <summary>
    /// Verifies the default query shape and split include on MySQL 9.7.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task MySql97_preserves_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(IntegrationDatabaseTarget.MySql97, CancellationToken.None);

    /// <summary>
    /// Verifies the default query shape and split include on MariaDB 10.11.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task MariaDb1011_preserves_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None);

    /// <summary>
    /// Verifies the default query shape and split include on MariaDB 11.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task MariaDb114_preserves_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None);

    /// <summary>
    /// Verifies the default query shape and split include on MariaDB 11.8.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task MariaDb118_preserves_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None);

    /// <summary>
    /// Verifies the default query shape and split include on MariaDB 12.3.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task MariaDb123_preserves_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None);

    /// <summary>
    /// Verifies that explicit JSON translation preserves the same result on MySQL 8.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public Task MySql84_preserves_json_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MySql84,
            CancellationToken.None,
            useJsonParameter: true);

    /// <summary>
    /// Verifies that explicit JSON translation preserves the same result on MySQL 9.7.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public Task MySql97_preserves_json_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MySql97,
            CancellationToken.None,
            useJsonParameter: true);

    /// <summary>
    /// Verifies that explicit JSON translation preserves the same result on MariaDB 10.11.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public Task MariaDb1011_preserves_json_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb1011,
            CancellationToken.None,
            useJsonParameter: true);

    /// <summary>
    /// Verifies that explicit JSON translation preserves the same result on MariaDB 11.4.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public Task MariaDb114_preserves_json_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb114,
            CancellationToken.None,
            useJsonParameter: true);

    /// <summary>
    /// Verifies that explicit JSON translation preserves the same result on MariaDB 11.8.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public Task MariaDb118_preserves_json_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb118,
            CancellationToken.None,
            useJsonParameter: true);

    /// <summary>
    /// Verifies that explicit JSON translation preserves the same result on MariaDB 12.3.
    /// </summary>
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public Task MariaDb123_preserves_json_collection_membership_with_split_include()
        => VerifyCollectionMembershipWithSplitIncludeAsync(
            IntegrationDatabaseTarget.MariaDb123,
            CancellationToken.None,
            useJsonParameter: true);

    /// <summary>Verifies the collection membership with split include contract against the live database.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    /// <param name="useJsonParameter">Whether to opt into JSON collection-parameter translation.</param>
    private static async Task VerifyCollectionMembershipWithSplitIncludeAsync(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken,
        bool useJsonParameter = false
    )
    {
        // Arrange
        var builder = IntegrationTestDbContextOptions.Create<CollectionDefaultContext>();
        builder.UseMySql(
            IntegrationTestEnvironment.GetConnectionString(target),
            IntegrationTestEnvironment.GetServerVersion(target),
            options =>
            {
                options.DefaultGuidFormat(MySqlGuidFormat.Char36);

                if (useJsonParameter)
                {
                    options.UseParameterizedCollectionMode(ParameterTranslationMode.Parameter);
                }
            });

        await using var context = new CollectionDefaultContext(builder.Options);
        await DropTablesAsync(context, cancellationToken);

        var includedRequestId = Guid.Parse("a671f743-7ac1-4273-9563-f9b5278e4790");
        var deletedRequestId = Guid.Parse("40fa3317-3e10-40b1-a777-95673252e29c");
        var unrelatedRequestId = Guid.Parse("9381e986-9175-4cfd-b582-70e655e7ad7e");

        try
        {
            await context.Database.ExecuteSqlRawAsync(
                context.Database.GenerateCreateScript(),
                cancellationToken);

            context.Approvals.AddRange(
                new CollectionApproval
                {
                    Id = Guid.Parse("6820c935-35b3-4b6d-b0de-9c86bc1eb5a2"),
                    RequestId = includedRequestId,
                    Responses =
                    [
                        new CollectionResponse { Id = 1 },
                        new CollectionResponse { Id = 2 },
                    ],
                },
                new CollectionApproval
                {
                    Id = Guid.Parse("de57cd5f-78f9-4024-a4f9-92a4212c11d8"),
                    RequestId = deletedRequestId,
                    IsDeleted = true,
                    Responses = [new CollectionResponse { Id = 3 }],
                },
                new CollectionApproval
                {
                    Id = Guid.Parse("09690e72-8b5e-4782-b51c-b196ca8986e1"),
                    RequestId = unrelatedRequestId,
                    Responses = [new CollectionResponse { Id = 4 }],
                });

            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();

            var requestIds = new[] { includedRequestId, deletedRequestId };

            // Act
            var query = context
                .Approvals
                .AsNoTracking()
                .Where(approval => !approval.IsDeleted)
                .Where(approval => requestIds.Contains(approval.RequestId))
                .Include(approval => approval.Responses)
                .AsSplitQuery();

            var sql = query.ToQueryString();
            var responses = await query.ToDictionaryAsync(
                approval => approval.RequestId,
                approval => approval.Responses,
                cancellationToken);

            // Assert
            Assert.Contains("@requestIds", sql, StringComparison.Ordinal);

            if (useJsonParameter)
            {
                Assert.Contains("JSON_TABLE", sql, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains(" IN (", sql, StringComparison.Ordinal);
                Assert.DoesNotContain("JSON_TABLE", sql, StringComparison.Ordinal);
            }

            Assert.Single(responses);
            Assert.Equal(
                [1, 2],
                responses[includedRequestId]
                    .Select(response => response.Id)
                    .Order());

            Assert.False(responses.ContainsKey(deletedRequestId));
            Assert.False(responses.ContainsKey(unrelatedRequestId));
        }
        finally
        {
            await DropTablesAsync(context, CancellationToken.None);
        }
    }

    /// <summary>Drops the tables using the caller's cancellation policy.</summary>
    /// <param name="context">The context whose mapped test tables are removed.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task DropTablesAsync(
        CollectionDefaultContext context,
        CancellationToken cancellationToken
    )
    {
        await context.Database.ExecuteSqlRawAsync(
            $"DROP TABLE IF EXISTS `{ResponseTableName}`",
            cancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            $"DROP TABLE IF EXISTS `{ApprovalTableName}`",
            cancellationToken);
    }

    private sealed class CollectionDefaultContext : DbContext
    {
        public CollectionDefaultContext(
            DbContextOptions<CollectionDefaultContext> options
        ) : base(options) { }

        public DbSet<CollectionApproval> Approvals => Set<CollectionApproval>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<CollectionApproval>(approval =>
            {
                approval.ToTable(ApprovalTableName);
                approval.HasKey(row => row.Id);
                approval
                    .HasMany(row => row.Responses)
                    .WithOne()
                    .HasForeignKey(response => response.ApprovalId);
            });

            modelBuilder.Entity<CollectionResponse>(response =>
            {
                response.ToTable(ResponseTableName);
                response.HasKey(row => row.Id);
            });
        }
    }

    private sealed class CollectionApproval
    {
        public Guid Id { get; init; }

        public Guid RequestId { get; init; }

        public bool IsDeleted { get; init; }

        public List<CollectionResponse> Responses { get; init; } = [];
    }

    private sealed class CollectionResponse
    {
        public int Id { get; init; }

        public Guid ApprovalId { get; init; }
    }
}
