namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

[DbContext(typeof(TimestampRepairMigrationContext))]
[Migration(TimestampRepairMigrationContract.InvalidMigration)]
internal sealed class TimestampRepairInvalidMigration : Migration
{
    /// <inheritdoc />
    protected override void Up(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.AlterColumn<DateTime>(
        name: "OccurredAt",
        table: TimestampRepairMigrationContract.Table,
        type: "timestamp(6)",
        nullable: false,
        oldClrType: typeof(DateTime),
        oldType: "timestamp(6)",
        oldNullable: true);

    /// <inheritdoc />
    protected override void Down(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.AlterColumn<DateTime>(
        name: "OccurredAt",
        table: TimestampRepairMigrationContract.Table,
        type: "timestamp(6)",
        nullable: true,
        oldClrType: typeof(DateTime),
        oldType: "timestamp(6)");
}
