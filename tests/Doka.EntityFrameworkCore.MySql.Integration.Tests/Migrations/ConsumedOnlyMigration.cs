namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

[DbContext(typeof(ConsumedOnlyMigrationContext))]
[Migration(ConsumedOnlyMigrationContract.MigrationId)]
internal sealed class ConsumedOnlyMigration : Migration
{
    /// <inheritdoc />
    protected override void Up(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.Operations.Add(new ConsumedOnlyMigrationOperation());

    /// <inheritdoc />
    protected override void Down(
        MigrationBuilder migrationBuilder
    ) => migrationBuilder.Operations.Add(new ConsumedOnlyMigrationOperation());
}
