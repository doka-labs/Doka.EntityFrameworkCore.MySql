namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Live coverage for migrations that change a temporal table in several steps
/// while the provider maintains its history table and triggers.
/// </summary>
[IntegrationDatabaseTest]
public sealed partial class MySqlTemporalMigrationTests
{
    /// <summary>Supplies every selected engine with temporal tables.</summary>
    public static TheoryData<string> AllTargets => SelectTargets(static target
        => target is not IntegrationDatabaseTarget.MySql80);

    /// <summary>Supplies the selected engines whose history tables the provider maintains itself.</summary>
    public static TheoryData<string> Targets => SelectTargets(static target
        => target is IntegrationDatabaseTarget.MySql84 or IntegrationDatabaseTarget.MySql97);

    /// <summary>Supplies the selected engines that version a table themselves.</summary>
    public static TheoryData<string> NativeTargets => SelectTargets(static target
        => target is IntegrationDatabaseTarget.MariaDb1011
            or IntegrationDatabaseTarget.MariaDb114
            or IntegrationDatabaseTarget.MariaDb118
            or IntegrationDatabaseTarget.MariaDb123);

    /// <summary>Verifies two column renames in one migration.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TwoRenames_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(static entity => ConfigureColumns(entity, "NewLeft", "NewRight")),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies two added columns in one migration.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TwoAddedColumns_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureTwoAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a rename next to an added column.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_RenameAndAddedColumn_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureRenamedAndAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a dropped column next to a rename.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_DroppedAndRenamedColumn_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(static entity => ConfigureLeft(entity, "NewLeft")),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a dropped column next to an added column.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_DroppedAndAddedColumn_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureDroppedAndAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a rename next to a changed column type.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_RenameAndAlteredColumn_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureRenamedAndAltered),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies an index rename between two column changes.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_IndexRenamedBetweenColumnChanges_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureIndexed),
            new TableState(ConfigureIndexedRenamedAndAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies that both period columns can be renamed.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_PeriodColumnsRenamed_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureOriginal, PeriodStart: "ValidFrom", PeriodEnd: "ValidTo"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a column rename next to a table rename.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TableAndColumnRenamed_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(
                static entity => ConfigureColumns(entity, "NewLeft", "OldRight"),
                Name: "Entry",
                HistoryName: "Entry_History"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies an added column next to a table rename.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TableRenamedAndColumnAdded_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureAdded, Name: "Entry", HistoryName: "Entry_History"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a dropped column next to a table rename.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TableRenamedAndColumnDropped_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(
                static entity => ConfigureLeft(entity, "OldLeft"),
                Name: "Entry",
                HistoryName: "Entry_History"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a changed column type next to a table rename.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TableRenamedAndColumnAltered_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureAltered, Name: "Entry", HistoryName: "Entry_History"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies that a new history table name renames the history table.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_HistoryTableRenamed_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureOriginal, HistoryName: "Archive"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies a new history table name next to a rename and an added column.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_HistoryTableAndColumnRenamed_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureRenamedAndAdded, HistoryName: "Archive"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies columns added while the table becomes temporal.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TemporalActivatedAndColumnsAdded_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal, IsTemporal: false),
            new TableState(ConfigureTwoAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies that generated columns can be dropped together.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TwoGeneratedColumnsDropped_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureGenerated),
            new TableState(ConfigureOriginal),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies that a data statement between two column changes still writes the history.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_RowsWrittenBetweenColumnChanges_RecordsOldValues(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureDroppedAndAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(
            CancellationToken.None,
            operations => MoveDropBehindUpdate(operations, schema.TableName));

        // Assert
        Assert.Equal(["10"], await schema.ReadHistoryAsync("`OldLeft`", CancellationToken.None));
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies that a history row leaves out a generated column that is dropped later.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_GeneratedColumnDroppedAfterRowsAreWritten_RecordsOldValues(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOneGenerated),
            new TableState(ConfigureAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(
            CancellationToken.None,
            operations => MoveDropBehindUpdate(operations, schema.TableName));

        // Assert
        Assert.Equal(["10"], await schema.ReadHistoryAsync("`OldLeft`", CancellationToken.None));
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies that a table renamed while it stops being temporal keeps no trigger.</summary>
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
    [MemberData(nameof(AllTargets))]
    public async Task Migrate_TableRenamedAndTemporalRemoved_LeavesWritableTable(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal),
            new TableState(ConfigureOriginal, Name: "Entry", IsTemporal: false),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("UPDATE {0} SET `Marker` = 2;", CancellationToken.None);

        // Assert
        Assert.Empty(await schema.ReadTriggerEventsAsync(CancellationToken.None));
        Assert.Empty(await schema.ReadColumnsAsync(schema.HistoryTableName, CancellationToken.None));
    }

    /// <summary>Verifies that a table can be renamed while it becomes temporal.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
    ])]
    [MemberData(nameof(Targets))]
    public async Task Migrate_TableRenamedAndTemporalActivated_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal, IsTemporal: false),
            new TableState(ConfigureTwoAdded, Name: "Entry", HistoryName: "Entry_History"),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);

        // Assert
        await AssertHistoryIsWrittenAsync(schema);
    }

    /// <summary>Verifies columns added while a table becomes natively system-versioned.</summary>
    /// <param name="target">The selected database target.</param>
    [RequiresDatabaseTargetsTheory(
    [
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123,
    ])]
    [MemberData(nameof(NativeTargets))]
    public async Task Migrate_SystemVersioningActivatedAndColumnsAdded_KeepsHistory(
        string target
    )
    {
        // Arrange
        await using var schema = await TemporalSchema.CreateAsync(
            target,
            new TableState(ConfigureOriginal, IsTemporal: false),
            new TableState(ConfigureTwoAdded),
            CancellationToken.None);

        // Act
        await schema.MigrateAsync(CancellationToken.None);
        await schema.ExecuteAsync("UPDATE {0} SET `Marker` = 2;", CancellationToken.None);

        // Assert
        Assert.Equal(["1", "2"], await schema.ReadVersionsAsync("`Marker`", CancellationToken.None));
    }

    private static void ConfigureOriginal(
        EntityTypeBuilder entity
    ) => ConfigureColumns(entity, "OldLeft", "OldRight");

    private static void ConfigureColumns(
        EntityTypeBuilder entity,
        string leftColumn,
        string rightColumn
    )
    {
        ConfigureLeft(entity, leftColumn);

        entity
            .Property<int>("Right")
            .HasColumnName(rightColumn);
    }

    private static void ConfigureLeft(
        EntityTypeBuilder entity,
        string leftColumn
    ) => entity
        .Property<int>("Left")
        .HasColumnName(leftColumn);

    private static void ConfigureAdded(
        EntityTypeBuilder entity
    )
    {
        ConfigureOriginal(entity);
        entity.Property<int?>("Added");
    }

    private static void ConfigureTwoAdded(
        EntityTypeBuilder entity
    )
    {
        ConfigureAdded(entity);
        entity.Property<int?>("Zone");
    }

    private static void ConfigureRenamedAndAdded(
        EntityTypeBuilder entity
    )
    {
        ConfigureColumns(entity, "NewLeft", "OldRight");
        entity.Property<int?>("Added");
    }

    private static void ConfigureDroppedAndAdded(
        EntityTypeBuilder entity
    )
    {
        ConfigureLeft(entity, "OldLeft");
        entity.Property<int?>("Added");
    }

    private static void ConfigureAltered(
        EntityTypeBuilder entity
    )
    {
        ConfigureLeft(entity, "OldLeft");

        entity
            .Property<long>("Right")
            .HasColumnName("OldRight");
    }

    private static void ConfigureRenamedAndAltered(
        EntityTypeBuilder entity
    )
    {
        ConfigureLeft(entity, "NewLeft");

        entity
            .Property<long>("Right")
            .HasColumnName("OldRight");
    }

    private static void ConfigureIndexed(
        EntityTypeBuilder entity
    )
    {
        ConfigureOriginal(entity);

        entity
            .HasIndex("Left")
            .HasDatabaseName("IX_Old");
    }

    private static void ConfigureIndexedRenamedAndAdded(
        EntityTypeBuilder entity
    )
    {
        ConfigureRenamedAndAdded(entity);

        entity
            .HasIndex("Left")
            .HasDatabaseName("IX_New");
    }

    private static void ConfigureOneGenerated(
        EntityTypeBuilder entity
    )
    {
        ConfigureOriginal(entity);

        entity
            .Property<int>("First")
            .HasComputedColumnSql("`OldLeft` + 1", stored: true);
    }

    private static void ConfigureGenerated(
        EntityTypeBuilder entity
    )
    {
        ConfigureOneGenerated(entity);

        entity
            .Property<int>("Second")
            .HasComputedColumnSql("`OldLeft` + 2", stored: true);
    }

    private static void MoveDropBehindUpdate(
        List<MigrationOperation> operations,
        string tableName
    )
    {
        var drop = operations
            .OfType<DropColumnOperation>()
            .Single();

        operations.Remove(drop);
        operations.Add(new SqlOperation { Sql = $"UPDATE `{tableName}` SET `Added` = `OldLeft`;" });
        operations.Add(drop);
    }
}
