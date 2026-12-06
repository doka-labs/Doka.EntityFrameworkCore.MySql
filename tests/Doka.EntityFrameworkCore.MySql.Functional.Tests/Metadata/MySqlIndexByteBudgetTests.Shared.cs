namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlIndexByteBudgetTests
{
    /// <summary>
    /// Physical column aliases on a shared table retain one compatible length
    /// when their separate model indexes impose different budgets.
    /// </summary>
    [Fact]
    public void Shared_table_column_aliases_share_the_strictest_implicit_length()
    {
        // Arrange
        using var context = CreateContext("shared-table");

        // Act
        var model = context.GetService<IDesignTimeModel>()
            .Model;

        var ownerProperty = model.FindEntityType(typeof(BudgetOwner))!.FindProperty(nameof(BudgetOwner.Code))!;
        var detailProperty = model.FindEntityType(typeof(BudgetDetail))!.FindProperty(nameof(BudgetDetail.Code))!;

        // Assert
        Assert.Equal(68, ownerProperty.GetMaxLength());
        Assert.Equal(68, detailProperty.GetMaxLength());
        Assert.Equal(
            ConfigurationSource.Convention,
            ((IConventionProperty)ownerProperty).GetMaxLengthConfigurationSource());

        Assert.Equal(
            ConfigurationSource.Convention,
            ((IConventionProperty)detailProperty).GetMaxLengthConfigurationSource());
    }

    /// <summary>
    /// A deliberate TEXT or BLOB prefix is a bounded key part even when the
    /// stored value itself is unbounded.
    /// </summary>
    [Theory]
    [InlineData("text-prefix", 68)]
    [InlineData("blob-prefix", 255)]
    public void Explicit_large_object_prefix_reserves_only_its_deliberate_width(
        string scenario,
        int expectedLength
    )
    {
        // Arrange
        using var context = CreateContext(scenario);

        // Act
        var entity = context.Model.FindEntityType("Budget")!;

        // Assert
        Assert.Equal(expectedLength, entity.FindProperty("B")!.GetMaxLength());
        Assert.Equal(
            [700, 0],
            Assert
                .Single(entity.GetIndexes())
                .GetMySqlIndexPrefixLengths());
    }

    /// <summary>
    /// An oversized explicit large-object prefix cannot be hidden by shortening
    /// the other implicit key part.
    /// </summary>
    [Fact]
    public void Oversized_large_object_prefix_fails_closed()
    {
        // Arrange
        using var context = CreateContext("text-prefix-overlong");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => _ = context.Model);

        // Assert
        Assert.Contains("minimum implicit lengths", exception.Message, StringComparison.Ordinal);
    }

    private sealed class BudgetOwner
    {
        public int Id { get; init; }

        public string Code { get; init; } = string.Empty;

        public string Spare { get; init; } = string.Empty;

        public string Payload { get; init; } = string.Empty;

        public BudgetDetail Detail { get; init; } = new();
    }

    private sealed class BudgetDetail
    {
        public string Code { get; init; } = string.Empty;

        public string Wide { get; init; } = string.Empty;
    }
}
