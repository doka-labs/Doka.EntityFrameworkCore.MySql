namespace Doka.EntityFrameworkCore.MySql.Tests;

/// <summary>
/// Verifies that collection Includes on ordinary entities pass the materialized-source Include validation.
/// </summary>
public sealed class MySqlMaterializedSourceIncludeValidatorTests
{
    /// <summary>Sibling collections below a shared collection prefix compile under either splitting behavior.</summary>
    [Theory]
    [InlineData(QuerySplittingBehavior.SingleQuery, false)]
    [InlineData(QuerySplittingBehavior.SplitQuery, false)]
    [InlineData(QuerySplittingBehavior.SingleQuery, true)]
    [InlineData(QuerySplittingBehavior.SplitQuery, true)]
    public void Sibling_collections_below_a_shared_collection_compile(
        QuerySplittingBehavior behavior,
        bool compositeKeys
    )
    {
        // Arrange
        using var context = CreateContext(behavior, compositeKeys);
        var query = context
            .Set<Root>()
            .Include(root => root.Children)
            .ThenInclude(link => link.Child)
            .ThenInclude(child => child.Translations)
            .Include(root => root.Children)
            .ThenInclude(link => link.Child)
            .ThenInclude(child => child.Scale)
            .ThenInclude(scale => scale!.Steps);

        // Act
        var recordedException = Record.Exception(query.ToQueryString);

        // Assert
        Assert.Null(recordedException);
    }

    /// <summary>The same sibling collections compile when the deeper branch is included first.</summary>
    [Theory]
    [InlineData(QuerySplittingBehavior.SingleQuery, false)]
    [InlineData(QuerySplittingBehavior.SplitQuery, false)]
    [InlineData(QuerySplittingBehavior.SingleQuery, true)]
    [InlineData(QuerySplittingBehavior.SplitQuery, true)]
    public void Sibling_collections_compile_with_the_deeper_branch_first(
        QuerySplittingBehavior behavior,
        bool compositeKeys
    )
    {
        // Arrange
        using var context = CreateContext(behavior, compositeKeys);
        var query = context
            .Set<Root>()
            .Include(root => root.Children)
            .ThenInclude(link => link.Child)
            .ThenInclude(child => child.Scale)
            .ThenInclude(scale => scale!.Steps)
            .Include(root => root.Children)
            .ThenInclude(link => link.Child)
            .ThenInclude(child => child.Translations);

        // Act
        var recordedException = Record.Exception(query.ToQueryString);

        // Assert
        Assert.Null(recordedException);
    }

    /// <summary>Branches that continue into nested collections and a second root collection compile.</summary>
    [Theory]
    [InlineData(QuerySplittingBehavior.SingleQuery, false)]
    [InlineData(QuerySplittingBehavior.SplitQuery, false)]
    [InlineData(QuerySplittingBehavior.SingleQuery, true)]
    [InlineData(QuerySplittingBehavior.SplitQuery, true)]
    public void Nested_collection_branches_with_a_second_root_collection_compile(
        QuerySplittingBehavior behavior,
        bool compositeKeys
    )
    {
        // Arrange
        using var context = CreateContext(behavior, compositeKeys);
        var query = context
            .Set<Root>()
            .Include(root => root.Children)
            .ThenInclude(link => link.Child)
            .ThenInclude(child => child.Translations)
            .Include(root => root.Children)
            .ThenInclude(link => link.Child)
            .ThenInclude(child => child.Scale)
            .ThenInclude(scale => scale!.Steps)
            .ThenInclude(step => step.Translations)
            .Include(root => root.Tags);

        // Act
        var recordedException = Record.Exception(query.ToQueryString);

        // Assert
        Assert.Null(recordedException);
    }

    private static BranchContext CreateContext(
        QuerySplittingBehavior behavior,
        bool compositeKeys
    ) => compositeKeys
        ? new CompositeKeyBranchContext(behavior)
        : new BranchContext(behavior);

    private class BranchContext : DbContext
    {
        private readonly QuerySplittingBehavior _behavior;

        public BranchContext(
            QuerySplittingBehavior behavior
        )
        {
            _behavior = behavior;
        }

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder
        ) => optionsBuilder.UseMySql(
            "Server=localhost;Database=unused;User ID=unused;Password=unused",
            MySqlServerVersion.MariaDb(new Version(11, 8, 8)),
            options => options.UseQuerySplittingBehavior(_behavior));

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        ) => modelBuilder.Entity<Root>();
    }

    // WHY: Every key column of an outer level becomes one more identifier projection of the split
    // command, so wide keys move the binding indexes of the inner shaper the furthest.
    private sealed class CompositeKeyBranchContext : BranchContext
    {
        public CompositeKeyBranchContext(
            QuerySplittingBehavior behavior
        ) : base(behavior) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder
                .Entity<Root>()
                .HasKey(root => new
                {
                    root.Id,
                    root.Tenant,
                    root.Region,
                });

            modelBuilder
                .Entity<RootChild>()
                .HasKey(link => new
                {
                    link.Id,
                    link.Tenant,
                    link.Region,
                });

            modelBuilder
                .Entity<RootChild>()
                .HasOne(link => link.Root)
                .WithMany(root => root.Children)
                .HasForeignKey(link => new
                {
                    link.RootId,
                    link.Tenant,
                    link.Region,
                });

            modelBuilder
                .Entity<RootTag>()
                .HasOne(tag => tag.Root)
                .WithMany(root => root.Tags)
                .HasForeignKey(tag => new
                {
                    tag.RootId,
                    tag.Tenant,
                    tag.Region,
                });
        }
    }

    private sealed class Root
    {
        public int Id { get; init; }

        public int Tenant { get; init; }

        public int Region { get; init; }

        public List<RootChild> Children { get; init; } = [];

        public List<RootTag> Tags { get; init; } = [];
    }

    private sealed class RootChild
    {
        public int Id { get; init; }

        public int Tenant { get; init; }

        public int Region { get; init; }

        public int RootId { get; init; }

        public Root Root { get; init; } = null!;

        public int ChildId { get; init; }

        public Child Child { get; init; } = null!;
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class Child
    {
        public int Id { get; set; }

        public List<Translation> Translations { get; set; } = [];

        public Scale? Scale { get; set; }
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class Scale
    {
        public int Id { get; set; }

        public int ChildId { get; set; }

        public Child Child { get; set; } = null!;

        public List<ScaleStep> Steps { get; set; } = [];
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class ScaleStep
    {
        public int Id { get; set; }

        public int ScaleId { get; set; }

        public Scale Scale { get; set; } = null!;

        public List<Translation> Translations { get; set; } = [];
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class Translation
    {
        public int Id { get; set; }

        public string Text { get; set; } = string.Empty;
    }

    private sealed class RootTag
    {
        public int Id { get; init; }

        public int Tenant { get; init; }

        public int Region { get; init; }

        public int RootId { get; init; }

        public Root Root { get; init; } = null!;
    }
}
