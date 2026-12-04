namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Update;

/// <summary>
/// Runs the relational store-generated key fixup contract against MySQL and
/// MariaDB. The inherited cases cover relationship fixup across one-to-one,
/// one-to-many, unidirectional, overlapping, and partially tracked graphs.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class StoreGeneratedFixupMySqlTest
    : StoreGeneratedFixupRelationalTestBase<
        StoreGeneratedFixupMySqlTest.StoreGeneratedFixupMySqlFixture>
{
    public StoreGeneratedFixupMySqlTest(
        StoreGeneratedFixupMySqlFixture fixture
    ) : base(fixture) { }

    protected override bool EnforcesFKs => true;

    /// <summary>
    /// Verifies that a temporary key can be promoted to a permanent value without
    /// leaking its deterministic test value into subsequent specification runs.
    /// </summary>
    [Fact]
    public Task Temp_values_can_be_made_permanent() => ExecuteWithStrategyInTransactionAsync(async context =>
    {
        // Arrange
        await context
            .Set<TestTemp>()
            .ExecuteDeleteAsync();

        var entry = context.Add(new TestTemp());
        var keyWasTemporary = entry.Property(e => e.Id)
            .IsTemporary;

        var nonKeyWasTemporary = entry.Property(e => e.NotId)
            .IsTemporary;

        var temporaryValue = entry.Property(e => e.Id)
            .CurrentValue;

        // Act
        entry.Property(e => e.Id)
            .IsTemporary = false;

        await context.SaveChangesAsync();

        // Assert
        Assert.True(keyWasTemporary);
        Assert.False(nonKeyWasTemporary);
        Assert.False(
            entry.Property(e => e.Id)
                .IsTemporary);

        Assert.Equal(
            temporaryValue,
            entry.Property(e => e.Id)
                .CurrentValue);
    });

    protected override void UseTransaction(
        DatabaseFacade facade,
        IDbContextTransaction transaction
    ) => facade.UseTransaction(transaction.GetDbTransaction());

    /// <summary>
    /// Routes the official relational fixup model through the provider's real
    /// test-store lifecycle.
    /// </summary>
    public sealed class StoreGeneratedFixupMySqlFixture :
        StoreGeneratedFixupRelationalFixtureBase
    {
        protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
    }
}
