namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlIncompleteDiscriminatorIntegrationTests
{
    private static Task VerifyIncompleteConvertedMappingAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    ) => probe == DiscriminatorProbe.Sql
        ? VerifyIncompleteConvertedMappingSqlAsync(target)
        : VerifyIncompleteConvertedMappingExecutionAsync(target, probe, cancellationToken);

    private static async Task VerifyIncompleteConvertedMappingSqlAsync(
        IntegrationDatabaseTarget target
    )
    {
        // Arrange
        await using var context = new IncompleteConvertedDiscriminatorContext(
            CreateOptions<IncompleteConvertedDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        // Act
        var sql = query.ToQueryString();

        // Assert
        Assert.Contains("WHERE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            $"_utf8mb4 X'{Convert.ToHexString(Encoding.UTF8.GetBytes(KnownConvertedValue))}'",
            sql,
            StringComparison.Ordinal);
    }

    private static async Task VerifyIncompleteConvertedMappingExecutionAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new IncompleteConvertedDiscriminatorContext(
            CreateOptions<IncompleteConvertedDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        await RecreateConvertedTableWithUnknownDiscriminatorAsync(context, cancellationToken)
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
            AssertKnownConvertedEntity(entities);
        }
        finally
        {
            await DropTableAsync(context, ConvertedTableName, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static Task VerifyCompleteConvertedMappingAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    ) => probe == DiscriminatorProbe.Sql
        ? VerifyCompleteConvertedMappingSqlAsync(target)
        : VerifyCompleteConvertedMappingExecutionAsync(target, probe, cancellationToken);

    private static async Task VerifyCompleteConvertedMappingSqlAsync(
        IntegrationDatabaseTarget target
    )
    {
        // Arrange
        await using var context = new CompleteConvertedDiscriminatorContext(
            CreateOptions<CompleteConvertedDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        // Act
        var sql = query.ToQueryString();

        // Assert
        Assert.DoesNotContain("WHERE", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task VerifyCompleteConvertedMappingExecutionAsync(
        IntegrationDatabaseTarget target,
        DiscriminatorProbe probe,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        await using var context = new CompleteConvertedDiscriminatorContext(
            CreateOptions<CompleteConvertedDiscriminatorContext>(target));

        var query = context
            .Entities
            .AsNoTracking()
            .OrderBy(entity => entity.Id);

        await RecreateConvertedTableWithUnknownDiscriminatorAsync(context, cancellationToken)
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
            AssertUnknownDiscriminatorException(exception, nameof(ConvertedDiscriminator.Future));
        }
        finally
        {
            await DropTableAsync(context, ConvertedTableName, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static void AssertKnownConvertedEntity(
        IReadOnlyCollection<ConvertedDiscriminatorEntity> entities
    )
    {
        var entity = Assert.Single(entities);
        Assert.IsType<KnownConvertedDiscriminatorEntity>(entity);
        Assert.Equal(1, entity.Id);
        Assert.Equal(ConvertedDiscriminator.Known, entity.Discriminator);
    }

    /// <summary>
    /// Recreates converted table with unknown discriminator for the integration contract.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel setup and execution.</param>
    /// <param name="context">The context used for the database operation.</param>
    private static async Task RecreateConvertedTableWithUnknownDiscriminatorAsync(
        DbContext context,
        CancellationToken cancellationToken
    )
    {
        await DropTableAsync(context, ConvertedTableName, cancellationToken)
            .ConfigureAwait(false);

        await context
            .Database
            .ExecuteSqlRawAsync(
                $"""
                CREATE TABLE `{ConvertedTableName}` (
                    `Id` int NOT NULL,
                    `Discriminator` char(16) NOT NULL,
                    `Name` varchar(100) NOT NULL,
                    `KnownValue` varchar(100) NULL,
                    CONSTRAINT `PK_{ConvertedTableName}` PRIMARY KEY (`Id`)
                ) CHARACTER SET utf8mb4;
                """,
                cancellationToken)
            .ConfigureAwait(false);

        // Parameterize fixture rows so the query assertion, not test SQL,
        // qualifies the provider's escaping of the converted value.
        await context
            .Database
            .ExecuteSqlRawAsync(
                $"INSERT INTO `{ConvertedTableName}` (`Id`, `Discriminator`, `Name`, `KnownValue`) "
                + "VALUES (1, {0}, 'known', 'mapped'), (2, {1}, 'future', NULL);",
                new object[] { KnownConvertedValue, "F" },
                cancellationToken)
            .ConfigureAwait(false);
    }

    private abstract class ConvertedDiscriminatorContext : DbContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        protected ConvertedDiscriminatorContext(
            DbContextOptions options
        ) : base(options) { }

        public DbSet<ConvertedDiscriminatorEntity> Entities => Set<ConvertedDiscriminatorEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<ConvertedDiscriminatorEntity>(entity =>
            {
                entity.ToTable(ConvertedTableName);
                entity.HasKey(item => item.Id);
                entity
                    .Property(item => item.Name)
                    .HasMaxLength(100);

                entity
                    .Property(item => item.Discriminator)
                    .HasConversion<TestEnumValueConverter<ConvertedDiscriminator>>()
                    .HasMaxLength(16)
                    .IsFixedLength();
            });

            modelBuilder.Entity<KnownConvertedDiscriminatorEntity>(entity => entity
                .Property(item => item.KnownValue)
                .HasMaxLength(100));

            ConfigureDiscriminator(modelBuilder);
        }

        protected abstract void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        );
    }

    private sealed class IncompleteConvertedDiscriminatorContext : ConvertedDiscriminatorContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        public IncompleteConvertedDiscriminatorContext(
            DbContextOptions<IncompleteConvertedDiscriminatorContext> options
        ) : base(options) { }

        protected override void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        ) => modelBuilder
            .Entity<ConvertedDiscriminatorEntity>()
            .HasDiscriminator(entity => entity.Discriminator)
            .HasValue<KnownConvertedDiscriminatorEntity>(ConvertedDiscriminator.Known)
            .IsComplete(false);
    }

    private sealed class CompleteConvertedDiscriminatorContext : ConvertedDiscriminatorContext
    {
        /// <summary>Initializes the context with its supplied options and model settings.</summary>
        public CompleteConvertedDiscriminatorContext(
            DbContextOptions<CompleteConvertedDiscriminatorContext> options
        ) : base(options) { }

        protected override void ConfigureDiscriminator(
            ModelBuilder modelBuilder
        ) => modelBuilder
            .Entity<ConvertedDiscriminatorEntity>()
            .HasDiscriminator(entity => entity.Discriminator)
            .HasValue<KnownConvertedDiscriminatorEntity>(ConvertedDiscriminator.Known)
            .IsComplete();
    }

    private abstract class ConvertedDiscriminatorEntity
    {
        public int Id { get; init; }

        public ConvertedDiscriminator Discriminator { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class KnownConvertedDiscriminatorEntity : ConvertedDiscriminatorEntity
    {
        public string? KnownValue { get; init; }
    }

    private enum ConvertedDiscriminator
    {
        [JsonStringEnumMemberName(KnownConvertedValue)]
        Known,

        [EnumMember(Value = "F")]
        Future,
    }

    private sealed class TestEnumValueConverter<TEnum> : ValueConverter<TEnum, string>
        where TEnum : struct, Enum
    {
        public TestEnumValueConverter()
            : base(
                value => GetName(value),
                value => GetValue(value)) { }

        private static string GetName(
            TEnum value
        )
        {
            var member = typeof(TEnum)
                .GetMember(value.ToString())
                .Single();

            var jsonName = member.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()
                ?.Name;

            var enumMemberName = member.GetCustomAttribute<EnumMemberAttribute>()
                ?.Value;

            return jsonName ?? enumMemberName ?? value.ToString();
        }

        private static TEnum GetValue(
            string value
        ) => Enum
            .GetValues<TEnum>()
            .Single(candidate => string.Equals(GetName(candidate), value, StringComparison.OrdinalIgnoreCase));
    }
}
