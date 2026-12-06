namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>Contains the models responsibility for MySqlPrimitiveCollectionParameterTests.</summary>
public sealed partial class MySqlPrimitiveCollectionParameterTests
{
    private sealed class PrimitiveCollectionContext : DbContext
    {
        public PrimitiveCollectionContext(
            DbContextOptions<PrimitiveCollectionContext> options
        ) : base(options) { }

        public DbSet<PrimitiveCollectionEntity> Items => Set<PrimitiveCollectionEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<PrimitiveCollectionEntity>(entity =>
            {
                entity.HasKey(item => item.Id);
                entity
                    .Property(item => item.BinaryId)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

                entity
                    .Property(item => item.OptionalBinaryId)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Binary16);

                entity
                    .Property(item => item.OptionalCharId)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

                entity
                    .Property(item => item.CharId)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Char36);

                entity
                    .Property(item => item.Name)
                    .HasMaxLength(64)
                    .UseCollation("utf8mb4_bin");

                entity
                    .Property(item => item.OptionalName)
                    .HasMaxLength(64)
                    .UseCollation("utf8mb4_bin");

                entity
                    .Property(item => item.ConvertedName)
                    .HasConversion(
                        value => "db-" + value,
                        value => value.Substring(3))
                    .HasMaxLength(64)
                    .UseCollation("utf8mb4_bin");

                entity
                    .Property(item => item.ConvertedText)
                    .HasConversion(
                        value => value.Value,
                        value => new TextValue(value))
                    .HasMaxLength(64)
                    .UseCollation("utf8mb4_bin");

                entity
                    .Property(item => item.Status)
                    .HasConversion<string>()
                    .HasMaxLength(16)
                    .UseCollation("utf8mb4_bin");

                entity
                    .Property(item => item.OptionalStatus)
                    .HasConversion<string>()
                    .HasMaxLength(16)
                    .UseCollation("utf8mb4_bin");

                entity
                    .Property(item => item.ConvertedPrice)
                    .HasConversion(
                        value => value.Value,
                        value => new PriceValue(value))
                    .HasPrecision(10, 1);

                entity
                    .Property(item => item.ConvertedGuid)
                    .HasConversion(
                        value => value.Value,
                        value => new StrongGuid(value))
                    .HasColumnType("binary(16)");

                entity
                    .Property(item => item.ConvertedDuration)
                    .HasConversion(
                        value => value.Value,
                        value => new ElapsedValue(value))
                    .HasPrecision(0);

                entity
                    .Property(item => item.ConvertedTimestamp)
                    .HasConversion(
                        value => value.UtcDateTime,
                        value => new DateTimeOffset(value, TimeSpan.Zero))
                    .HasPrecision(0);

                entity
                    .Property(item => item.ConvertedPayload)
                    .HasConversion(
                        value => Encoding.UTF8.GetBytes(value.Value),
                        value => new BinaryValue(Encoding.UTF8.GetString(value)))
                    .HasColumnType("varbinary(8)");

                entity
                    .Property(item => item.Price)
                    .HasPrecision(10, 1);

                entity
                    .Property(item => item.OccurredAt)
                    .HasPrecision(0);

                entity
                    .Property(item => item.BirthDate)
                    .HasColumnType("date");

                entity
                    .Property(item => item.RecordedAt)
                    .HasColumnType("timestamp(0)");

                entity
                    .Property(item => item.CalendarDate)
                    .HasColumnType("date");

                entity
                    .Property(item => item.StartsAt)
                    .HasPrecision(0);

                entity
                    .Property(item => item.Duration)
                    .HasPrecision(0);

                entity
                    .Property(item => item.Payload)
                    .HasColumnType("varbinary(32)");

                entity
                    .PrimitiveCollection(item => item.GuidValues)
                    .HasColumnType("json");

                entity
                    .PrimitiveCollection(item => item.StringValues)
                    .HasColumnType("json");
            });
        }
    }

    private sealed class PrimitiveCollectionEntity
    {
        public int Id { get; init; }

        public Guid BinaryId { get; init; }

        public Guid? OptionalBinaryId { get; init; }

        public Guid? OptionalCharId { get; init; }

        public Guid CharId { get; init; }

        public string Name { get; init; } = string.Empty;

        public string? OptionalName { get; init; }

        public string ConvertedName { get; init; } = string.Empty;

        public TextValue ConvertedText { get; init; }

        public CollectionStatus Status { get; init; }

        public CollectionStatus? OptionalStatus { get; init; }

        public PriceValue ConvertedPrice { get; init; }

        public StrongGuid ConvertedGuid { get; init; }

        public ElapsedValue ConvertedDuration { get; init; }

        public DateTimeOffset ConvertedTimestamp { get; init; }

        public BinaryValue ConvertedPayload { get; init; }

        public decimal Price { get; init; }

        public DateTime OccurredAt { get; init; }

        public DateTime BirthDate { get; init; }

        public DateTime RecordedAt { get; init; }

        public DateOnly CalendarDate { get; init; }

        public TimeOnly StartsAt { get; init; }

        public TimeSpan Duration { get; init; }

        public byte[] Payload { get; init; } = [];

        public Guid[] GuidValues { get; init; } = [];

        public string[] StringValues { get; init; } = [];
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private enum CollectionStatus
    {
        Inactive,
        Active,
    }

    private readonly record struct PriceValue(decimal Value);

    private readonly record struct StrongGuid(Guid Value);

    private readonly record struct ElapsedValue(TimeSpan Value);

    private readonly record struct TextValue(string Value);

    private readonly record struct BinaryValue(string Value);
}
