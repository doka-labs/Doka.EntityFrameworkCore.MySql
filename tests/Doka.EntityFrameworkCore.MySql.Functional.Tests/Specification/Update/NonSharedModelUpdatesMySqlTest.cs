namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Update;

/// <summary>
/// Executes the official non-shared update model against the provider's real
/// modification-command pipeline.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class NonSharedModelUpdatesMySqlTest : NonSharedModelUpdatesTestBase
{
    public NonSharedModelUpdatesMySqlTest(
        NonSharedFixture fixture
    ) : base(fixture) { }

    protected override ITestStoreFactory NonSharedTestStoreFactory => MySqlTestStoreFactory.Instance;

    /// <inheritdoc />
    public override async Task DbUpdateException_Entries_is_correct_with_multiple_inserts(
        bool async
    )
    {
        if (!MySqlTestEnvironment.ServerVersion.IsMariaDb)
        {
            await base
                .DbUpdateException_Entries_is_correct_with_multiple_inserts(
                    async);

            return;
        }

        var contextFactory = await InitializeNonSharedTest<DbContext>(
            onModelCreating: modelBuilder => modelBuilder
                .Entity<Blog>()
                .HasIndex(blog => blog.Name)
                .IsUnique());

        await ExecuteWithStrategyInTransactionAsync(
            contextFactory,
            async context =>
            {
                context.Add(new Blog { Name = "Blog2" });
                await context.SaveChangesAsync();
            },
            async context =>
            {
                context.Add(new Blog { Name = "Blog1" });
                context.Add(new Blog { Name = "Blog2" });
                context.Add(new Blog { Name = "Blog3" });

                var exception = async
                    ? await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync())
                    : Assert.Throws<DbUpdateException>(() => context.SaveChanges());

                // MariaDB aborts the complete multi-row INSERT before RETURNING
                // produces rows. Error 1062 identifies the duplicate value and
                // key, but no VALUES-row ordinal. Retaining every entry is the
                // only deterministic and privacy-safe attribution.
                Assert.Collection(
                    exception
                        .Entries
                        .Select(entry => (Blog)entry.Entity)
                        .OrderBy(blog => blog.Name, StringComparer.Ordinal),
                    blog => Assert.Equal("Blog1", blog.Name),
                    blog => Assert.Equal("Blog2", blog.Name),
                    blog => Assert.Equal("Blog3", blog.Name));
            });
    }
}
