namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlComprehensiveCoverageTests
{
    // ======================================================================
    // -- Scaffolding: Live Round-Trip --
    // ======================================================================

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql84)]
    public async Task Scaffolding_roundtrip_on_mysql84() => await RunScaffoldingRoundTripTest(
        IntegrationDatabaseTarget.MySql84,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql97)]
    public async Task Scaffolding_roundtrip_on_mysql97() => await RunScaffoldingRoundTripTest(
        IntegrationDatabaseTarget.MySql97,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb1011)]
    public async Task Scaffolding_roundtrip_on_mariadb1011() => await RunScaffoldingRoundTripTest(
        IntegrationDatabaseTarget.MariaDb1011,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb118)]
    public async Task Scaffolding_roundtrip_on_mariadb118() => await RunScaffoldingRoundTripTest(
        IntegrationDatabaseTarget.MariaDb118,
        CancellationToken.None);

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb123)]
    public async Task Scaffolding_roundtrip_on_mariadb123() => await RunScaffoldingRoundTripTest(
        IntegrationDatabaseTarget.MariaDb123,
        CancellationToken.None);

    /// <summary>Runs the scaffolding round trip test integration scenario.</summary>
    /// <param name="target">The database engine selected for this scenario.</param>
    /// <param name="cancellationToken">The cancellation token to observe during database work.</param>
    private static async Task RunScaffoldingRoundTripTest(
        IntegrationDatabaseTarget target,
        CancellationToken cancellationToken
    )
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(target);

        // Create a schema with diverse column types.
        await using var setupConn = new MySqlConnection(connectionString);
        await setupConn.OpenAsync(cancellationToken: cancellationToken);

        await ExecuteRawAsync(setupConn, "DROP TABLE IF EXISTS `ScaffoldChild`;", cancellationToken);
        await ExecuteRawAsync(setupConn, "DROP TABLE IF EXISTS `ScaffoldParent`;", cancellationToken);

        await ExecuteRawAsync(
            setupConn,
            """
            CREATE TABLE `ScaffoldParent` (
                `Id` int NOT NULL AUTO_INCREMENT,
                `Name` varchar(200) NOT NULL,
                `Score` decimal(10,2) NOT NULL,
                `CreatedAt` datetime(6) NOT NULL,
                `BirthDate` date NULL,
                `IsActive` tinyint(1) NOT NULL DEFAULT 1,
                PRIMARY KEY (`Id`),
                INDEX `IX_ScaffoldParent_Name` (`Name`)
            ) CHARACTER SET utf8mb4;
            """,
            cancellationToken);

        await ExecuteRawAsync(
            setupConn,
            """
            CREATE TABLE `ScaffoldChild` (
                `Id` int NOT NULL AUTO_INCREMENT,
                `ParentId` int NOT NULL,
                `Description` longtext NULL,
                PRIMARY KEY (`Id`),
                CONSTRAINT `FK_Child_Parent` FOREIGN KEY (`ParentId`) REFERENCES `ScaffoldParent` (`Id`) ON DELETE CASCADE
            ) CHARACTER SET utf8mb4;
            """,
            cancellationToken);

        try
        {
            // Scaffold the database model using the real factory.
            var services = new ServiceCollection();
            services.AddEntityFrameworkDokaMySqlDesignTime();
            await using var serviceProvider = services.BuildServiceProvider();

            var factory = serviceProvider.GetRequiredService<IDatabaseModelFactory>();

            // Act
            var model = factory.Create(
                connectionString,
                new DatabaseModelFactoryOptions(
                    tables:
                    [
                        "ScaffoldParent",
                        "ScaffoldChild",
                    ]));

            // Assert
            Assert.Equal(2, model.Tables.Count);
            var parentTable = model.Tables.First(t => t.Name == "ScaffoldParent");
            var childTable = model.Tables.First(t => t.Name == "ScaffoldChild");

            // Verify columns on parent.
            Assert.Contains(parentTable.Columns, c => c.Name == "Id");
            Assert.Contains(
                parentTable.Columns,
                c => c.Name == "Name" && c.StoreType!.Contains("varchar", StringComparison.OrdinalIgnoreCase));

            Assert.Contains(
                parentTable.Columns,
                c => c.Name == "Score" && c.StoreType!.Contains("decimal", StringComparison.OrdinalIgnoreCase));

            Assert.Contains(parentTable.Columns, c => c.Name == "CreatedAt");
            Assert.Contains(parentTable.Columns, c => c.Name == "IsActive");

            // Verify FK from child to parent.
            Assert.Single(childTable.ForeignKeys);
            var fk = childTable.ForeignKeys.First();

            Assert.Equal("ScaffoldParent", fk.PrincipalTable.Name);
            Assert.Equal(ReferentialAction.Cascade, fk.OnDelete);

            // Verify index on parent.
            Assert.Contains(parentTable.Indexes, i => i.Name == "IX_ScaffoldParent_Name");
        }
        finally
        {
            await ExecuteRawAsync(setupConn, "DROP TABLE IF EXISTS `ScaffoldChild`;", CancellationToken.None);
            await ExecuteRawAsync(setupConn, "DROP TABLE IF EXISTS `ScaffoldParent`;", CancellationToken.None);
        }
    }
}
