namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlProviderConnectionContractTests
{
    /// <summary>Verifies a matched-row update succeeds even when its stored value does not change.</summary>
    /// <param name="bootstrap">The configured connection ownership path.</param>
    /// <param name="useAsync">Whether to exercise asynchronous persistence and reads.</param>
    /// <param name="converterBacked">Whether normalization makes a CLR change store-equivalent.</param>
    [Theory]
    [InlineData("connection-string", false, false)]
    [InlineData("connection-string", true, false)]
    [InlineData("connection-string", false, true)]
    [InlineData("connection-string", true, true)]
    [InlineData("db-connection", false, false)]
    [InlineData("db-connection", true, false)]
    [InlineData("db-connection", false, true)]
    [InlineData("db-connection", true, true)]
    [InlineData("data-source", false, false)]
    [InlineData("data-source", true, false)]
    [InlineData("data-source", false, true)]
    [InlineData("data-source", true, true)]
    public async Task Matched_row_semantics_preserve_semantically_unchanged_updates(
        string bootstrap,
        bool useAsync,
        bool converterBacked
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<MatchedRowContext>(bootstrap, requireUserVariables: false);
        await using var context = new MatchedRowContext(lease.Options);

        await ResetMatchedRowTableAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            context.Items.AddRange(CreateMatchedRowItems());

            int inserted;

            if (useAsync)
            {
                inserted = await context.SaveChangesAsync(CancellationToken.None);
            }
            else
            {
                // WHY: The synchronous case qualifies the complete sync persistence path.
                // ReSharper disable once MethodHasAsyncOverload
                inserted = context.SaveChanges();
            }

            // WHY: Both rows must exist before either unchanged-update case runs.
            Assert.Equal(2, inserted);
            context.ChangeTracker.Clear();

            var id = converterBacked
                ? 2
                : 1;

            MatchedRowItem item;

            if (useAsync)
            {
                item = await context.Items.SingleAsync(row => row.Id == id, CancellationToken.None);
            }
            else
            {
                // WHY: Sync reads are part of this independently qualified API path.
                // ReSharper disable once MethodHasAsyncOverload
                item = context.Items.Single(row => row.Id == id);
            }

            if (converterBacked)
            {
                item.NormalizedValue = "STABLE";
            }
            else
            {
                context
                    .Entry(item)
                    .Property(row => row.Value)
                    .IsModified = true;
            }

            // Act
            int saved;

            if (useAsync)
            {
                saved = await context.SaveChangesAsync(CancellationToken.None);
            }
            else
            {
                // WHY: This row-count assertion must exercise synchronous SaveChanges.
                // ReSharper disable once MethodHasAsyncOverload
                saved = context.SaveChanges();
            }

            // Assert
            Assert.Equal(1, saved);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync(
                $"DROP TABLE IF EXISTS `{MatchedRowTable}`;",
                CancellationToken.None);
        }
    }

    /// <summary>Verifies matched-row semantics still reject each real concurrency conflict.</summary>
    /// <param name="deletedRow">Whether the row was deleted rather than its token changed.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Matched_row_semantics_preserve_real_concurrency_conflicts(
        bool deletedRow
    )
    {
        // Arrange
        await using var lease = CreateOptionsLease<MatchedRowContext>(
            "connection-string",
            requireUserVariables: false);

        await using var context = new MatchedRowContext(lease.Options);

        await ResetMatchedRowTableAsync(context, cancellationToken: CancellationToken.None);

        try
        {
            context.Items.AddRange(CreateMatchedRowItems());

            // WHY: Seed completeness prevents a missing fixture row from
            // masquerading as the intended optimistic-concurrency conflict.
            Assert.Equal(2, await context.SaveChangesAsync(CancellationToken.None));
            context.ChangeTracker.Clear();

            var id = deletedRow
                ? 1
                : 2;

            var item = await context.Items.SingleAsync(row => row.Id == id, CancellationToken.None);
            var interference = deletedRow
                ? $"DELETE FROM `{MatchedRowTable}` WHERE `Id` = 1;"
                : $"UPDATE `{MatchedRowTable}` SET `Token` = 'token-c' WHERE `Id` = 2;";

            await context.Database.ExecuteSqlRawAsync(interference, CancellationToken.None);
            item.Value = "local-update";

            // Act
            var exception = await Record.ExceptionAsync(() => context.SaveChangesAsync(CancellationToken.None));

            // Assert
            Assert.IsType<DbUpdateConcurrencyException>(exception);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync(
                $"DROP TABLE IF EXISTS `{MatchedRowTable}`;",
                CancellationToken.None);
        }
    }

    private static MatchedRowItem[] CreateMatchedRowItems() =>
    [
        new()
        {
            Id = 1,
            Value = "unchanged",
            NormalizedValue = "stable",
            Token = "token-a",
        },
        new()
        {
            Id = 2,
            Value = "converter",
            NormalizedValue = "stable",
            Token = "token-b",
        },
    ];

    /// <summary>
    /// Recreates the matched-row contract table for an independent scenario.
    /// </summary>
    /// <param name="cancellationToken">The token to observe while performing this operation.</param>
    /// <param name="context">The context used by this scenario.</param>
    private static async Task ResetMatchedRowTableAsync(
        DbContext context,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        await context.Database.ExecuteSqlRawAsync(
            $"DROP TABLE IF EXISTS `{MatchedRowTable}`;",
            cancellationToken);

        await context.Database.ExecuteSqlRawAsync(
            $"CREATE TABLE `{MatchedRowTable}` ("
            + "`Id` int NOT NULL, "
            + "`Value` varchar(64) NOT NULL, "
            + "`NormalizedValue` varchar(64) NOT NULL, "
            + "`Token` varchar(64) NOT NULL, "
            + "PRIMARY KEY (`Id`));",
            cancellationToken);
    }

    private sealed class MatchedRowContext : DbContext
    {
        public MatchedRowContext(
            DbContextOptions<MatchedRowContext> options
        ) : base(options) { }

        public DbSet<MatchedRowItem> Items => Set<MatchedRowItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            var entity = modelBuilder.Entity<MatchedRowItem>();
            entity.ToTable(MatchedRowTable);
            entity.HasKey(item => item.Id);
            entity
                .Property(item => item.Value)
                .HasMaxLength(64);

            entity
                .Property(item => item.Token)
                .HasMaxLength(64)
                .IsConcurrencyToken();

            entity
                .Property(item => item.NormalizedValue)
                .HasMaxLength(64)
                .HasConversion(
                    value => value.ToLowerInvariant(),
                    value => value);
        }
    }

    private sealed class MatchedRowItem
    {
        public int Id { get; init; }

        public string Value { get; set; } = string.Empty;

        public string NormalizedValue { get; set; } = string.Empty;

        public string Token { get; init; } = string.Empty;
    }
}
