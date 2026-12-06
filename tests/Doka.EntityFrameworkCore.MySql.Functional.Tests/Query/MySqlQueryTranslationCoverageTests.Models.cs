namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

/// <summary>Shares the models responsibility without changing the test fixture.</summary>
public sealed partial class MySqlQueryTranslationCoverageTests
{
    private sealed class CoverageEntity
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? OptionalText { get; init; }
        public string Category { get; init; } = string.Empty;
        public double Score { get; init; }
        public double AltScore { get; init; }
        public int AltId { get; init; }
        public int SignedValue { get; init; }
        public long SignedLongValue { get; init; }
        public uint UnsignedValue { get; init; }
        public ulong UnsignedLongValue { get; init; }
        public int ShiftCount { get; init; }
        public Guid Token { get; init; }
        public Guid TextToken { get; init; }
        public Guid? OptionalToken { get; init; }
        public int? OptionalNumber { get; init; }
        public DateTime? OptionalCreatedAt { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateOnly BirthDate { get; init; }
        public TimeOnly StartTime { get; init; }
        public TimeSpan Duration { get; init; }
        public bool IsActive { get; init; }
        public byte[] BinaryData { get; init; } = [];
        public UnsupportedLikeValue CustomValue { get; init; }
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private enum UnsupportedLikeValue
    {
        First,
        Second,
    }

    private sealed class CoverageContext : DbContext
    {
        public CoverageContext(
            DbContextOptions<CoverageContext> options
        ) : base(options) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<CoverageEntity>(e =>
            {
                e.ToTable("CoverageEntities");
                e.HasKey(x => x.Id);
                e
                    .Property(x => x.CustomValue)
                    .HasConversion<int>();

                e
                    .Property(x => x.TextToken)
                    .HasMySqlGuidFormat(MySqlGuidFormat.Char36);
            });
        }
    }
}
