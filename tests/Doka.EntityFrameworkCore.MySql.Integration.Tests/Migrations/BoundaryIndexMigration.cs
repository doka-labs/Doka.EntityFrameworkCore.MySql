namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

[DbContext(typeof(BoundaryIndexMigrationContext))]
[Migration(IndexKeyMigrationContract.BoundaryMigration)]
internal sealed class BoundaryIndexMigration : Migration
{
    /// <inheritdoc />
    protected override void Up(
        MigrationBuilder migrationBuilder
    )
    {
        migrationBuilder
            .CreateTable(
                name: IndexKeyMigrationContract.BoundaryTable,
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "varchar(768)", maxLength: 768, nullable: false),
                },
                constraints: table => table.PrimaryKey("PK_DokaBoundaryIndexProbe", item => item.Id))
            .Annotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        migrationBuilder.CreateIndex(
            name: IndexKeyMigrationContract.BoundaryIndex,
            table: IndexKeyMigrationContract.BoundaryTable,
            column: "Value");
    }

    /// <inheritdoc />
    protected override void Down(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.DropTable(IndexKeyMigrationContract.BoundaryTable);
}
