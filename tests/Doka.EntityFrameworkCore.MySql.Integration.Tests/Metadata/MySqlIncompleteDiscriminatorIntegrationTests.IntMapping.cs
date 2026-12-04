namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlIncompleteDiscriminatorIntegrationTests
{
    private static Task VerifyIncompleteIntMappingAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    ) => probe == DiscriminatorProbe.Sql
        ? VerifyIncompleteIntMappingSqlAsync(target)
        : VerifyIncompleteIntMappingExecutionAsync(target, probe, cancellationToken);

    private static async Task VerifyIncompleteIntMappingSqlAsync(
        IntegrationDatabaseTarget target
    )
    {
        // Arrange
        await using var context = new IncompleteIntDiscriminatorContext(
            CreateOptions<IncompleteIntDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        // Act
        var sql = query.ToQueryString();

        // Assert
        Assert.Contains("WHERE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(nameof(IntDiscriminatorEntity.Discriminator), sql, StringComparison.Ordinal);
    }

    private static async Task VerifyIncompleteIntMappingExecutionAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new IncompleteIntDiscriminatorContext(
            CreateOptions<IncompleteIntDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        await RecreateIntTableWithUnknownDiscriminatorAsync(context, cancellationToken)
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
            AssertKnownIntEntity(entities);
        }
        finally
        {
            await DropTableAsync(context, IntTableName, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static Task VerifyCompleteIntMappingAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    ) => probe == DiscriminatorProbe.Sql
        ? VerifyCompleteIntMappingSqlAsync(target)
        : VerifyCompleteIntMappingExecutionAsync(target, probe, cancellationToken);

    private static async Task VerifyCompleteIntMappingSqlAsync(
        IntegrationDatabaseTarget target
    )
    {
        // Arrange
        await using var context = new CompleteIntDiscriminatorContext(
            CreateOptions<CompleteIntDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        // Act
        var sql = query.ToQueryString();

        // Assert
        Assert.DoesNotContain("WHERE", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task VerifyCompleteIntMappingExecutionAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new CompleteIntDiscriminatorContext(
            CreateOptions<CompleteIntDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        await RecreateIntTableWithUnknownDiscriminatorAsync(context, cancellationToken)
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
            AssertUnknownDiscriminatorException(exception, "2");
        }
        finally
        {
            await DropTableAsync(context, IntTableName, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static void AssertKnownIntEntity(
        IReadOnlyCollection<IntDiscriminatorEntity> entities
    )
    {
        var entity = Assert.Single(entities);
        Assert.IsType<KnownIntDiscriminatorEntity>(entity);
        Assert.Equal(1, entity.Id);
    }

    /// <summary>
    /// Recreates int table with unknown discriminator for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="context">The context used for the database operation.</param>
    private static async Task RecreateIntTableWithUnknownDiscriminatorAsync(
        DbContext context,
        CancellationToken cancellationToken
    )
    {
        await DropTableAsync(context, IntTableName, cancellationToken)
            .ConfigureAwait(false);

        await context
            .Database
            .ExecuteSqlRawAsync(
                $"""
                CREATE TABLE `{IntTableName}` (
                    `Id` int NOT NULL,
                    `Discriminator` int NOT NULL,
                    `Name` varchar(100) NOT NULL,
                    `KnownValue` varchar(100) NULL,
                    CONSTRAINT `PK_{IntTableName}` PRIMARY KEY (`Id`)
                ) CHARACTER SET utf8mb4;

                INSERT INTO `{IntTableName}` (`Id`, `Discriminator`, `Name`, `KnownValue`)
                VALUES
                    (1, 1, 'known', 'mapped'),
                    (2, 2, 'future', NULL);
                """,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private abstract class IntDiscriminatorContext : DbContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        protected IntDiscriminatorContext(
            DbContextOptions options
        ) : base(options) { }

        public DbSet<IntDiscriminatorEntity> Entities => Set<IntDiscriminatorEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<IntDiscriminatorEntity>(entity =>
            {
                entity.ToTable(IntTableName);
                entity.HasKey(item => item.Id);
                entity
                    .Property(item => item.Name)
                    .HasMaxLength(100);
            });

            modelBuilder.Entity<KnownIntDiscriminatorEntity>(entity => entity
                .Property(item => item.KnownValue)
                .HasMaxLength(100));

            ConfigureDiscriminator(modelBuilder);
        }

        protected abstract void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        );
    }

    private sealed class IncompleteIntDiscriminatorContext : IntDiscriminatorContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        public IncompleteIntDiscriminatorContext(
            DbContextOptions<IncompleteIntDiscriminatorContext> options
        ) : base(options) { }

        protected override void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        ) => modelBuilder
            .Entity<IntDiscriminatorEntity>()
            .HasDiscriminator(entity => entity.Discriminator)
            .HasValue<KnownIntDiscriminatorEntity>(1)
            .IsComplete(false);
    }

    private sealed class CompleteIntDiscriminatorContext : IntDiscriminatorContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        public CompleteIntDiscriminatorContext(
            DbContextOptions<CompleteIntDiscriminatorContext> options
        ) : base(options) { }

        protected override void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        ) => modelBuilder
            .Entity<IntDiscriminatorEntity>()
            .HasDiscriminator(entity => entity.Discriminator)
            .HasValue<KnownIntDiscriminatorEntity>(1)
            .IsComplete();
    }

    private abstract class IntDiscriminatorEntity
    {
        public int Id { get; init; }

        public int Discriminator { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class KnownIntDiscriminatorEntity : IntDiscriminatorEntity
    {
        public string? KnownValue { get; init; }
    }
}
