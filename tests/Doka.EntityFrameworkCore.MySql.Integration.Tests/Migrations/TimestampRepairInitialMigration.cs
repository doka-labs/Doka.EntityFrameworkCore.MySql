namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

[DbContext(typeof(TimestampRepairMigrationContext))]
[Migration(TimestampRepairMigrationContract.InitialMigration)]
internal sealed class TimestampRepairInitialMigration : Migration
{
    /// <inheritdoc />
    protected override void Up(
        MigrationBuilder migrationBuilder
    )
    {
        migrationBuilder.CreateTable(
            name: TimestampRepairMigrationContract.Table,
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                OccurredAt = table.Column<DateTime>(type: "timestamp(6)", nullable: true),
            },
            constraints: table =>
                table.PrimaryKey("PK_DokaTimestampRepairProbe", column => column.Id));

        migrationBuilder.InsertData(
            table: TimestampRepairMigrationContract.Table,
            columns: ["Id", "OccurredAt"],
            columnTypes: ["int", "timestamp(6)"],
            values: [1, null]);
    }

    /// <inheritdoc />
    protected override void Down(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.DropTable(TimestampRepairMigrationContract.Table);
}
