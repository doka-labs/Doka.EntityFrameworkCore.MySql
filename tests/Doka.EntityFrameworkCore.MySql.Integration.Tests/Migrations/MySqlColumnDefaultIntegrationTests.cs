namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

/// <summary>
/// Executes provider-generated column defaults against every supported server.
/// </summary>
[IntegrationDatabaseTest]
[Trait("Category", "MigrationContract")]
[Trait("VerificationLane", "FullIntegration")]
public sealed partial class MySqlColumnDefaultIntegrationTests
{
    private const string GuidDefaultHex = "0198BFE2557370008000000000000001";

    private static readonly Guid s_guidDefault = Guid.Parse("0198bfe2-5573-7000-8000-000000000001");

    private static readonly TimeSpan s_maximumTime = TimeSpan.FromHours(838)
        + TimeSpan.FromMinutes(59)
        + TimeSpan.FromSeconds(59);

    /// <summary>Returns one independently reported case per selected supported engine.</summary>
    public static IEnumerable<TheoryDataRow<string>> SelectedSupportedTargets => IntegrationTestEnvironment
        .GetSelectedTargets()
        .Where(target => IntegrationTestEnvironment
            .GetSupportedTargets()
            .Contains(target))
        .Select(target => new TheoryDataRow<string>(target.ToString()));

    /// <summary>Verifies a new row receives every declared column default.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task New_row_receives_every_declared_default(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.Created,
        VerifyInitialDefaultsAsync,
        CancellationToken.None);

    /// <summary>Verifies the JSON default column keeps its comment and invisibility.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Json_default_column_keeps_comment_and_invisibility(
        string targetName
    ) => WithDefaultTableAsync(targetName, DefaultTableStage.Created, VerifyJsonMetadataAsync, CancellationToken.None);

    /// <summary>Verifies the catalog stores the binary GUID default in the form of its engine.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Catalog_stores_the_guid_default_in_the_form_of_its_engine(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.Created,
        VerifyGuidCatalogDefaultAsync,
        CancellationToken.None);

    /// <summary>Verifies SHOW CREATE TABLE reports the GUID default where the engine preserves it.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Show_create_table_reports_the_guid_default_where_the_engine_preserves_it(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.Created,
        VerifyGuidShowCreateDefaultAsync,
        CancellationToken.None);

    /// <summary>Verifies added required columns backfill existing rows with their defaults.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Added_required_columns_backfill_existing_rows_with_their_defaults(
        string targetName
    ) => WithDefaultTableAsync(targetName, DefaultTableStage.Created, VerifyAddedColumnsAsync, CancellationToken.None);

    /// <summary>Verifies an altered default applies to new rows and keeps existing values.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Altered_default_applies_to_new_rows_and_keeps_existing_values(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.ColumnsAdded,
        VerifyAlteredDefaultAsync,
        CancellationToken.None);

    /// <summary>Verifies nullable temporal columns become required when a default repairs their rows.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Nullable_temporal_columns_become_required_with_a_repairing_default(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.DefaultAltered,
        VerifyNullableTemporalRepairAsync,
        CancellationToken.None);

    /// <summary>Verifies a repair default the server rejects leaves the column nullable.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Rejected_temporal_repair_default_leaves_the_column_nullable(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.DefaultAltered,
        VerifyInvalidTemporalRepairAsync,
        CancellationToken.None);

    /// <summary>Verifies constrained nullable columns are not repaired without an explicit default.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Constrained_nullable_columns_require_an_explicit_repair_default(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.DefaultAltered,
        VerifyImplicitConstrainedRepairAsync,
        CancellationToken.None);

    /// <summary>Verifies constrained nullable columns become required with explicit repair defaults.</summary>
    [RequiresSupportedDatabaseTargetTheory]
    [MemberData(nameof(SelectedSupportedTargets))]
    public Task Constrained_nullable_columns_become_required_with_explicit_repair_defaults(
        string targetName
    ) => WithDefaultTableAsync(
        targetName,
        DefaultTableStage.DefaultAltered,
        VerifyExplicitConstrainedRepairAsync,
        CancellationToken.None);

    private static MySqlConnection CreateConnection(
        IntegrationDatabaseTarget target
    ) => new(
        new MySqlConnectionStringBuilder(IntegrationTestEnvironment.GetConnectionString(target))
        {
            GuidFormat = MySqlConnector.MySqlGuidFormat.Binary16,
            Pooling = false,
        }.ConnectionString);

    private static async Task WithDefaultTableAsync(
        string targetName,
        DefaultTableStage stage,
        Func<DefaultTable, CancellationToken, Task> scenario,
        CancellationToken cancellationToken
    )
    {
        var target = Enum.Parse<IntegrationDatabaseTarget>(targetName);
        var serverVersion = IntegrationTestEnvironment.GetServerVersion(target);
        var tableName = $"ColumnDefaults_{Guid.NewGuid():N}";

        await using var connection = CreateConnection(target);
        await connection
            .OpenAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var context = new ColumnDefaultContext(
            IntegrationTestDbContextOptions
                .Create<ColumnDefaultContext>()
                .UseMySql(connection, serverVersion)
                .Options);

        var table = new DefaultTable(
            tableName,
            connection,
            serverVersion,
            context.GetService<IMigrationsSqlGenerator>(),
            context.Model,
            context.GetService<IRelationalConnection>());

        try
        {
            await ExecuteAsync(table, [CreateTableOperation(tableName)], cancellationToken)
                .ConfigureAwait(false);

            await ExecuteRawAsync(connection, $"INSERT INTO `{tableName}` (`Id`) VALUES (1);", cancellationToken)
                .ConfigureAwait(false);

            if (stage >= DefaultTableStage.ColumnsAdded)
            {
                await ExecuteAsync(
                        table,
                        [CreateAddedDateColumn(tableName), CreateAddedTimeColumn(tableName)],
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            if (stage >= DefaultTableStage.DefaultAltered)
            {
                await ExecuteAsync(table, [CreateAddedTimeDefaultChange(tableName)], cancellationToken)
                    .ConfigureAwait(false);

                await ExecuteRawAsync(connection, $"INSERT INTO `{tableName}` (`Id`) VALUES (2);", cancellationToken)
                    .ConfigureAwait(false);
            }

            await scenario(table, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            await ExecuteRawAsync(connection, $"DROP TABLE IF EXISTS `{tableName}`;", CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    private static Task ExecuteAsync(
        DefaultTable table,
        IReadOnlyList<MigrationOperation> operations,
        CancellationToken cancellationToken
    ) => ExecuteAsync(
        table.Generator,
        table.Model,
        table.RelationalConnection,
        operations,
        cancellationToken);

    private static AddColumnOperation CreateAddedDateColumn(
        string tableName
    ) => CreateColumn(
        tableName,
        "AddedDate",
        typeof(DateOnly),
        "date",
        new DateOnly(2027, 1, 2));

    private static AddColumnOperation CreateAddedTimeColumn(
        string tableName
    ) => CreateColumn(
        tableName,
        "AddedTime",
        typeof(TimeOnly),
        "time(6)",
        new TimeOnly(3, 4, 5).Add(TimeSpan.FromTicks(7_654_321)));

    private static AlterColumnOperation CreateAddedTimeDefaultChange(
        string tableName
    ) => new()
    {
        Table = tableName,
        Name = "AddedTime",
        ClrType = typeof(TimeOnly),
        ColumnType = "time(6)",
        IsNullable = false,
        DefaultValue = new TimeOnly(23, 59, 58).Add(TimeSpan.FromTicks(1_234_567)),
        OldColumn =
        {
            ClrType = typeof(TimeOnly),
            ColumnType = "time(6)",
            IsNullable = false,
            DefaultValue = CreateAddedTimeColumn(tableName)
                .DefaultValue,
        },
    };

    private static async Task VerifyAddedColumnsAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        MigrationOperation[] operations =
        [
            CreateAddedDateColumn(table.Name),
            CreateAddedTimeColumn(table.Name),
        ];

        // Act
        await ExecuteAsync(table, operations, cancellationToken)
            .ConfigureAwait(false);

        var existingRow = await ReadAddedDefaultsAsync(table, 1, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(new AddedDefaults("2027-01-02", "03:04:05.765432"), existingRow);
    }

    private static async Task VerifyAlteredDefaultAsync(
        DefaultTable table,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        MigrationOperation[] operations = [CreateAddedTimeDefaultChange(table.Name)];

        // Act
        await ExecuteAsync(table, operations, cancellationToken)
            .ConfigureAwait(false);

        await ExecuteRawAsync(table.Connection, $"INSERT INTO `{table.Name}` (`Id`) VALUES (2);", cancellationToken)
            .ConfigureAwait(false);

        var existingRow = await ReadAddedDefaultsAsync(table, 1, cancellationToken)
            .ConfigureAwait(false);

        var newRow = await ReadAddedDefaultsAsync(table, 2, cancellationToken)
            .ConfigureAwait(false);

        // Assert
        Assert.Equal(new AddedDefaults("2027-01-02", "03:04:05.765432"), existingRow);
        Assert.Equal(new AddedDefaults("2027-01-02", "23:59:58.123456"), newRow);
    }

    private enum DefaultTableStage
    {
        Created,
        ColumnsAdded,
        DefaultAltered,
    }

    private sealed record DefaultTable(
        string Name,
        MySqlConnection Connection,
        MySqlServerVersion ServerVersion,
        IMigrationsSqlGenerator Generator,
        IModel Model,
        IRelationalConnection RelationalConnection
    );

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed record AddedDefaults(
        string Date,
        string Time
    );
}
