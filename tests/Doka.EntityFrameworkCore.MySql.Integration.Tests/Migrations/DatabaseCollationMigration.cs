namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

[DbContext(typeof(DatabaseCollationMigrationContext))]
[Migration(DatabaseCollationMigrationContract.MigrationId)]
internal sealed class DatabaseCollationMigration : Migration
{
    /// <inheritdoc />
    protected override void Up(
        MigrationBuilder migrationBuilder
    )
    {
        migrationBuilder
            .AlterDatabase(collation: DatabaseCollationMigrationContract.RequiredCollation)
            .Annotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        CreateDependentTable(migrationBuilder);
    }

    /// <inheritdoc />
    protected override void Down(
        MigrationBuilder migrationBuilder
    )
    {
        migrationBuilder.DropTable(DatabaseCollationMigrationContract.DependentTable);
        migrationBuilder
            .AlterDatabase(
                collation: "utf8mb4_bin",
                oldCollation: DatabaseCollationMigrationContract.RequiredCollation)
            .Annotation(MySqlAnnotationNames.CharSet, "utf8mb4")
            .OldAnnotation(MySqlAnnotationNames.CharSet, "utf8mb4");
    }

    internal static void CreateDependentTable(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.CreateTable(
        name: DatabaseCollationMigrationContract.DependentTable,
        columns: table => new
        {
            Id = table.Column<int>(type: "int", nullable: false),
            PrincipalId = table.Column<string>(
                type: "char(36)",
                maxLength: 36,
                nullable: false,
                fixedLength: true),
        },
        constraints: table =>
        {
            table.PrimaryKey("PK_DokaCollationDependents", item => item.Id);
            table.ForeignKey(
                "FK_DokaCollationDependents_Principal",
                item => item.PrincipalId,
                DatabaseCollationMigrationContract.PrincipalTable,
                "Id",
                onDelete: ReferentialAction.Cascade);
        });
}
