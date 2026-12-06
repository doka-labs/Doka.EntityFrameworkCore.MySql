namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

[DbContext(typeof(IncompleteDatabaseCollationMigrationContext))]
[Migration(DatabaseCollationMigrationContract.IncompleteMigrationId)]
internal sealed class IncompleteDatabaseCollationMigration : Migration
{
    /// <inheritdoc />
    protected override void Up(
        MigrationBuilder migrationBuilder
    )
    {
        migrationBuilder
            .AlterDatabase()
            .Annotation(MySqlAnnotationNames.CharSet, "utf8mb4");

        DatabaseCollationMigration.CreateDependentTable(migrationBuilder);
    }

    /// <inheritdoc />
    protected override void Down(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.DropTable(DatabaseCollationMigrationContract.DependentTable);
}
