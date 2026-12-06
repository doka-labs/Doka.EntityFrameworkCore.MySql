namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlIncompleteDiscriminatorIntegrationTests
{
    private static Task VerifyIncompleteMappingAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    ) => probe == DiscriminatorProbe.Sql
        ? VerifyIncompleteMappingSqlAsync(target)
        : VerifyIncompleteMappingExecutionAsync(target, probe, cancellationToken);

    private static async Task VerifyIncompleteMappingSqlAsync(
        IntegrationDatabaseTarget target
    )
    {
        // Arrange
        await using var context = new IncompleteDiscriminatorContext(
            CreateOptions<IncompleteDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        // Act
        var sql = query.ToQueryString();

        // Assert
        Assert.Contains("WHERE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Known", sql, StringComparison.Ordinal);
    }

    private static async Task VerifyIncompleteMappingExecutionAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new IncompleteDiscriminatorContext(
            CreateOptions<IncompleteDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        await RecreateStringTableWithUnknownDiscriminatorAsync(context, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            // Act
            var entities = probe switch
            {
                DiscriminatorProbe.Sync => query.ToList(),
                DiscriminatorProbe.Async => await query
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false),
                _ => throw new ArgumentOutOfRangeException(nameof(probe)),
            };

            // Assert
            AssertKnownStringEntity(entities);
        }
        finally
        {
            await DropTableAsync(context, StringTableName, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static Task VerifyCompleteMappingAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    ) => probe == DiscriminatorProbe.Sql
        ? VerifyCompleteMappingSqlAsync(target)
        : VerifyCompleteMappingExecutionAsync(target, probe, cancellationToken);

    private static async Task VerifyCompleteMappingSqlAsync(
        IntegrationDatabaseTarget target
    )
    {
        // Arrange
        await using var context = new CompleteDiscriminatorContext(CreateOptions<CompleteDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        // Act
        var sql = query.ToQueryString();

        // Assert
        Assert.DoesNotContain("WHERE", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task VerifyCompleteMappingExecutionAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new CompleteDiscriminatorContext(CreateOptions<CompleteDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        await RecreateStringTableWithUnknownDiscriminatorAsync(context, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            // Act
            var exception = probe switch
            {
                DiscriminatorProbe.Sync => Assert.Throws<InvalidOperationException>(query.ToList),
                DiscriminatorProbe.Async => await Assert
                    .ThrowsAsync<InvalidOperationException>(async () => await query
                        .ToListAsync(cancellationToken)
                        .ConfigureAwait(false))
                    .ConfigureAwait(false),
                _ => throw new ArgumentOutOfRangeException(nameof(probe)),
            };

            // Assert
            AssertUnknownDiscriminatorException(exception, "Future");
        }
        finally
        {
            await DropTableAsync(context, StringTableName, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static void AssertKnownStringEntity(
        IReadOnlyCollection<DiscriminatorEntity> entities
    )
    {
        var entity = Assert.Single(entities);
        Assert.IsType<KnownDiscriminatorEntity>(entity);
        Assert.Equal(1, entity.Id);
    }

    /// <summary>
    /// Recreates string table with unknown discriminator for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="context">The context used for the database operation.</param>
    private static async Task RecreateStringTableWithUnknownDiscriminatorAsync(
        DbContext context,
        CancellationToken cancellationToken
    )
    {
        await DropTableAsync(context, StringTableName, cancellationToken)
            .ConfigureAwait(false);

        await context
            .Database
            .ExecuteSqlRawAsync(
                $"""
                CREATE TABLE `{StringTableName}` (
                    `Id` int NOT NULL,
                    `Discriminator` varchar(64) NOT NULL,
                    `Name` varchar(100) NOT NULL,
                    `KnownValue` varchar(100) NULL,
                    CONSTRAINT `PK_{StringTableName}` PRIMARY KEY (`Id`)
                ) CHARACTER SET utf8mb4;

                INSERT INTO `{StringTableName}` (`Id`, `Discriminator`, `Name`, `KnownValue`)
                VALUES
                    (1, 'Known', 'known', 'mapped'),
                    (2, 'Future', 'future', NULL);
                """,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private abstract class DiscriminatorContext : DbContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        protected DiscriminatorContext(
            DbContextOptions options
        ) : base(options) { }

        public DbSet<DiscriminatorEntity> Entities => Set<DiscriminatorEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<DiscriminatorEntity>(entity =>
            {
                entity.ToTable(StringTableName);
                entity.HasKey(item => item.Id);
                entity
                    .Property(item => item.Name)
                    .HasMaxLength(100);
            });

            modelBuilder.Entity<KnownDiscriminatorEntity>(entity => entity
                .Property(item => item.KnownValue)
                .HasMaxLength(100));

            ConfigureDiscriminator(modelBuilder);
        }

        protected abstract void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        );
    }

    private sealed class IncompleteDiscriminatorContext : DiscriminatorContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        public IncompleteDiscriminatorContext(
            DbContextOptions<IncompleteDiscriminatorContext> options
        ) : base(options) { }

        protected override void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder
                .Entity<DiscriminatorEntity>()
                .HasDiscriminator<string>("Discriminator")
                .IsComplete(false);

            modelBuilder
                .Entity<KnownDiscriminatorEntity>()
                .Metadata
                .SetDiscriminatorValue("Known");
        }
    }

    private sealed class CompleteDiscriminatorContext : DiscriminatorContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        public CompleteDiscriminatorContext(
            DbContextOptions<CompleteDiscriminatorContext> options
        ) : base(options) { }

        protected override void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        ) => modelBuilder
            .Entity<DiscriminatorEntity>()
            .HasDiscriminator()
            .HasValue<KnownDiscriminatorEntity>("Known")
            .IsComplete();
    }

    private abstract class DiscriminatorEntity
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class KnownDiscriminatorEntity : DiscriminatorEntity
    {
        public string? KnownValue { get; init; }
    }
}
