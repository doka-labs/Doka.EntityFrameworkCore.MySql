namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Live coverage for column renames whose table contains generated columns or
/// default expressions that read the renamed column.
/// </summary>

// WHY: A write after the migration belongs to the action. Only the server's result for a new
// row shows that it computes from the renamed column and not from values it stored before.
[IntegrationDatabaseTest]
public sealed partial class MySqlMigrationDependentRenameTests
{
    /// <summary>Supplies every selected engine that must accept the renames.</summary>
    public static TheoryData<string> Targets => SelectTargets(static _ => true);

    /// <summary>Supplies the selected engines whose history tables the provider maintains itself.</summary>
    public static TheoryData<string> EmulatedTemporalTargets => SelectTargets(static target
        => target is IntegrationDatabaseTarget.MySql84 or IntegrationDatabaseTarget.MySql97);

    /// <summary>Verifies that a rename succeeds when a virtual generated column reads the renamed column.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_VirtualColumnReadsIt_KeepsDataAndRedefinesExpression(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<string>("Text")
                    .HasColumnName("IdSort")
                    .HasMaxLength(100);

                entity
                    .Property<string>("Prefix")
                    .HasMaxLength(50)
                    .HasComputedColumnSql("LEFT(`IdSort`, 50)", stored: false);
            },
            static entity =>
            {
                entity
                    .Property<string>("Text")
                    .HasColumnName("SortState")
                    .HasMaxLength(100);

                entity
                    .Property<string>("Prefix")
                    .HasMaxLength(50)
                    .HasComputedColumnSql("LEFT(`SortState`, 50)", stored: false);
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`IdSort`) VALUES ('alpha');", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`SortState`) VALUES ('beta');", CancellationToken.None);

        // Assert
        Assert.Equal(["alpha", "beta"], await schema.ReadAsync("`Prefix`", CancellationToken.None));
    }

    /// <summary>Verifies a dependent column that is stored, required and uniquely indexed.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_StoredUniqueColumnReadsIt_KeepsDataAndIndex(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Old");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`Old` + 1", stored: true);

                entity
                    .HasIndex("Next")
                    .IsUnique();
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`New` + 1", stored: true);

                entity
                    .HasIndex("Next")
                    .IsUnique();
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1), (2);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`New`) VALUES (3);", CancellationToken.None);

        // Assert
        Assert.Equal(["2", "3", "4"], await schema.ReadAsync("`Next`", CancellationToken.None));
    }

    /// <summary>Verifies a column that reads the renamed column only through another generated column.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_ReadThroughAnotherGeneratedColumn_KeepsWholeChain(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Old");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`Old` + 1", stored: false);

                entity
                    .Property<int>("Product")
                    .HasComputedColumnSql("`Next` * 10", stored: true);
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`New` + 1", stored: false);

                entity
                    .Property<int>("Product")
                    .HasComputedColumnSql("`Next` * 10", stored: true);
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`New`) VALUES (2);", CancellationToken.None);

        // Assert
        Assert.Equal(["20", "30"], await schema.ReadAsync("`Product`", CancellationToken.None));
    }

    /// <summary>Verifies two renames that one generated column reads together.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_TwoRenamedColumnsReadTogether_KeepsData(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Left")
                    .HasColumnName("OldLeft");

                entity
                    .Property<int>("Right")
                    .HasColumnName("OldRight");

                entity
                    .Property<int>("Sum")
                    .HasComputedColumnSql("`OldLeft` + `OldRight`", stored: false);
            },
            static entity =>
            {
                entity
                    .Property<int>("Left")
                    .HasColumnName("NewLeft");

                entity
                    .Property<int>("Right")
                    .HasColumnName("NewRight");

                entity
                    .Property<int>("Sum")
                    .HasComputedColumnSql("`NewLeft` + `NewRight`", stored: false);
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`OldLeft`, `OldRight`) VALUES (1, 10);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`NewLeft`, `NewRight`) VALUES (2, 20);", CancellationToken.None);

        // Assert
        Assert.Equal(["11", "22"], await schema.ReadAsync("`Sum`", CancellationToken.None));
    }

    /// <summary>Verifies that a generated column and the column it reads can be renamed together.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_GeneratedColumnRenamedWithItsSource_KeepsData(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Old");

                entity
                    .Property<int>("Next")
                    .HasColumnName("OldNext")
                    .HasComputedColumnSql("`Old` + 1", stored: false);

                entity
                    .Property<int>("Product")
                    .HasComputedColumnSql("`OldNext` * 10", stored: false);
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasColumnName("NewNext")
                    .HasComputedColumnSql("`New` + 1", stored: false);

                entity
                    .Property<int>("Product")
                    .HasComputedColumnSql("`NewNext` * 10", stored: false);
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`New`) VALUES (2);", CancellationToken.None);

        // Assert
        Assert.Equal(
            ["2/20", "3/30"],
            await schema.ReadAsync("CONCAT(`NewNext`, '/', `Product`)", CancellationToken.None));
    }

    /// <summary>Verifies a default expression that reads the renamed column.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_DefaultExpressionReadsIt_KeepsDefault(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Old");

                entity
                    .Property<int>("Next")
                    .HasDefaultValueSql("(`Old` + 1)");
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasDefaultValueSql("(`New` + 1)");
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`, `Next`) VALUES (1, 7);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`New`) VALUES (2);", CancellationToken.None);

        // Assert
        Assert.Equal(["7", "3"], await schema.ReadAsync("`Next`", CancellationToken.None));
    }

    /// <summary>Verifies an expression that additionally reads a column added by the same migration.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_NewExpressionReadsAddedColumn_AppliesFinalExpression(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Old");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`Old` + 1", stored: false);
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Offset")
                    .HasDefaultValue(5);

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`New` + `Offset`", stored: false);
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`New`, `Offset`) VALUES (2, 7);", CancellationToken.None);

        // Assert
        Assert.Equal(["6", "9"], await schema.ReadAsync("`Next`", CancellationToken.None));
    }

    /// <summary>Verifies a dependent column that changes from virtual to stored in the same migration.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_DependentColumnBecomesStored_AppliesFinalStorage(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Old");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`Old` + 1", stored: false);
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`New` + 1", stored: true);
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        Assert.Equal(["2"], await schema.ReadAsync("`Next`", CancellationToken.None));
        Assert.Contains(
            "STORED",
            await schema.ReadColumnExtraAsync("Next", CancellationToken.None),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Verifies a rename that changes only the case while the expression keeps its text.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_OnlyCaseChanges_KeepsData(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("value");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`value` + 1", stored: false);
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Value");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`value` + 1", stored: false);
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`value`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("INSERT INTO {0} (`Value`) VALUES (2);", CancellationToken.None);

        // Assert
        Assert.Equal(["2", "3"], await schema.ReadAsync("`Next`", CancellationToken.None));
    }

    /// <summary>Verifies that the comment of a restated column keeps its backslash and quotes.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(Targets))]
    public async Task RenameColumn_DependentColumnHasEscapedComment_KeepsComment(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("Old");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`Old` + 1", stored: false)
                    .HasComment("next\\comment 'quoted'");
            },
            static entity =>
            {
                entity
                    .Property<int>("Value")
                    .HasColumnName("New");

                entity
                    .Property<int>("Next")
                    .HasComputedColumnSql("`New` + 1", stored: false)
                    .HasComment("next\\comment 'quoted'");
            },
            CancellationToken.None);

        await schema.ExecuteAsync("INSERT INTO {0} (`Old`) VALUES (1);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        Assert.Equal(["2"], await schema.ReadAsync("`Next`", CancellationToken.None));
        Assert.Equal("next\\comment 'quoted'", await schema.ReadColumnCommentAsync("Next", CancellationToken.None));
    }

    /// <summary>Verifies that a provider-maintained history table follows the rename.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory([IntegrationDatabaseTarget.MySql84, IntegrationDatabaseTarget.MySql97])]
    [MemberData(nameof(EmulatedTemporalTargets))]
    public async Task RenameColumn_TemporalTableWithDependentColumns_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await RenameSchema.CreateAsync(
            target,
            static entity =>
            {
                entity
                    .Property<int>("Left")
                    .HasColumnName("OldLeft");

                entity
                    .Property<int>("Right")
                    .HasColumnName("OldRight");

                entity
                    .Property<int>("Sum")
                    .HasComputedColumnSql("`OldLeft` + `OldRight`", stored: false);
            },
            static entity =>
            {
                entity
                    .Property<int>("Left")
                    .HasColumnName("NewLeft");

                entity
                    .Property<int>("Right")
                    .HasColumnName("NewRight");

                entity
                    .Property<int>("Sum")
                    .HasComputedColumnSql("`NewLeft` + `NewRight`", stored: false);
            },
            CancellationToken.None,
            temporal: true);

        await schema.ExecuteAsync("INSERT INTO {0} (`OldLeft`, `OldRight`) VALUES (1, 10);", CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("UPDATE {0} SET `NewLeft` = 2;", CancellationToken.None);

        // Assert
        Assert.Equal(["12"], await schema.ReadAsync("`Sum`", CancellationToken.None));
        Assert.Equal(["11"], await schema.ReadAsync("`Sum`", CancellationToken.None, schema.HistoryTableName));
    }
}
