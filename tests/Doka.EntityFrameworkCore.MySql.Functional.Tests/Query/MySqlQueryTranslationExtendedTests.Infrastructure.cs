namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlQueryTranslationExtendedTests
{
    private static DbContextOptions<EnumQueryContext> CreateEnumOptions()
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<EnumQueryContext>();
        builder.UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            MySqlServerVersion.MySql(new Version(8, 4, 0)));

        return builder.Options;
    }

    private static DbContextOptions<AutoIncludeContext> CreateAutoIncludeOptions()
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<AutoIncludeContext>();
        builder.UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            MySqlServerVersion.MySql(new Version(8, 4, 0)));

        return builder.Options;
    }

    private static DbContextOptions<JsonPropertyContext> CreateJsonOptions()
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<JsonPropertyContext>();
        builder.UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            MySqlServerVersion.MySql(new Version(8, 4, 0)));

        return builder.Options;
    }

    private static TranslationTestContext CreateContext()
        => CreateContext(MySqlServerVersion.MySql(new Version(8, 4, 0)));

    private static TranslationTestContext CreateContext(
        MySqlServerVersion serverVersion
    )
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<TranslationTestContext>();
        builder.UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            serverVersion);

        return new TranslationTestContext(builder.Options);
    }

    private static TranslationTestContext CreateMariaDbContext()
    {
        var builder = MySqlFunctionalTestOptions.CreateTransientBuilder<TranslationTestContext>();
        builder.UseMySql(
            "Server=localhost;Database=doka;User ID=root;Password=password;",
            MySqlServerVersion.MariaDb(new Version(11, 8, 0)));

        return new TranslationTestContext(builder.Options);
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private enum QueryStatus
    {
        Inactive = 0,
        Active = 1,
    }

    private sealed class EnumQueryEntity
    {
        public int Id { get; init; }
        public QueryStatus Status { get; init; }
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class EnumQueryContext : DbContext
    {
        public EnumQueryContext(
            DbContextOptions<EnumQueryContext> options
        ) : base(options) { }

        public DbSet<EnumQueryEntity> Items => Set<EnumQueryEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder
                .Entity<EnumQueryEntity>()
                .ToTable("EnumQueryEntities");
        }
    }

    private sealed class AutoIncludeBlog
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public List<AutoIncludePost> Posts { get; init; } = [];
    }

    private sealed class AutoIncludePost
    {
        public int Id { get; init; }
        public string Content { get; init; } = string.Empty;
        public int BlogId { get; init; }
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class AutoIncludeContext : DbContext
    {
        public AutoIncludeContext(
            DbContextOptions<AutoIncludeContext> options
        ) : base(options) { }

        public DbSet<AutoIncludeBlog> Blogs => Set<AutoIncludeBlog>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<AutoIncludeBlog>(entity =>
            {
                entity.ToTable("AutoIncludeBlogs");
                entity
                    .Navigation(b => b.Posts)
                    .AutoInclude();
            });

            modelBuilder
                .Entity<AutoIncludePost>()
                .ToTable("AutoIncludePosts");
        }
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class JsonPropertyContext : DbContext
    {
        public JsonPropertyContext(
            DbContextOptions<JsonPropertyContext> options
        ) : base(options) { }

        public DbSet<JsonPropertyEntity> Items => Set<JsonPropertyEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<JsonPropertyEntity>(entity =>
            {
                entity.ToTable("JsonPropertyEntities");
                entity.HasKey(e => e.Id);
                entity
                    .Property(e => e.Data)
                    .HasColumnType("json");
            });
        }
    }

    private sealed class JsonPropertyEntity
    {
        public int Id { get; init; }
        public JsonElement Data { get; init; }
    }

    private sealed class TranslationTestContext : DbContext
    {
        public TranslationTestContext(
            DbContextOptions<TranslationTestContext> options
        ) : base(options) { }

        public DbSet<TranslationTestItem> Items => Set<TranslationTestItem>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<TranslationTestItem>(entity =>
            {
                entity.ToTable("TranslationTestItems");
                entity.HasKey(e => e.Id);
            });
        }
    }

    private sealed class TranslationTestItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? NullableName { get; init; }
        public uint? NullableUnsignedValue { get; init; }
        public double Value { get; init; }
        public float SingleValue { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
