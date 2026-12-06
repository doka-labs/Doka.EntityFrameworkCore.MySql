namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

[DbContext(typeof(OverlongIndexMigrationContext))]
[Migration(IndexKeyMigrationContract.OverlongMigration)]
internal sealed class OverlongIndexMigration : Migration
{
    /// <inheritdoc />
    protected override void Up(
        MigrationBuilder migrationBuilder
    )
    {
        migrationBuilder
            .CreateTable(
                name: IndexKeyMigrationContract.OverlongTable,
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "varchar(800)", maxLength: 800, nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_DokaOverlongIndexProbe", item => item.Id))
            .Annotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        migrationBuilder.CreateIndex(
            name: IndexKeyMigrationContract.OverlongIndex,
            table: IndexKeyMigrationContract.OverlongTable,
            column: "Value");
    }

    /// <inheritdoc />
    protected override void Down(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.DropTable(IndexKeyMigrationContract.OverlongTable);
}
