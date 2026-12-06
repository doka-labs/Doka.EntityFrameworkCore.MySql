namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlComprehensiveCoverageTests
{
    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MySql80)]
    public async Task MySql80_tph_modeling()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MySql80);
        await using var context = new TphParityContext(
            CreateOptions<TphParityContext>(
                connectionString,
                MySqlServerVersion.MySql(
                    new Version(8, 0, 0),
                    MySqlServerVersionCompatibilityMode.AllowUnsupported)));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `Parity80Animals`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `Parity80Animals` (`Id` int NOT NULL AUTO_INCREMENT, `Type` varchar(64) NOT NULL, `Name` varchar(100) NOT NULL, `Breed` varchar(100) NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        try
        {
            context.Animals.Add(
                new ParityDog
                {
                    Name = "Buddy",
                    Breed = "Lab",
                });

            await context.SaveChangesAsync();

            // Act
            var dogs = await context
                .Animals
                .OfType<ParityDog>()
                .ToListAsync();

            // Assert
            Assert.Single(dogs);
            Assert.Equal("Lab", dogs[0].Breed);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `Parity80Animals`;");
        }
    }

    [RequiresDatabaseTargetFact(IntegrationDatabaseTarget.MariaDb114)]
    public async Task MariaDb114_tph_and_owned_modeling()
    {
        // Arrange
        var connectionString = IntegrationTestEnvironment.GetConnectionString(IntegrationDatabaseTarget.MariaDb114);
        await using var context = new TphParityContext(
            CreateOptions<TphParityContext>(connectionString, MySqlServerVersion.MariaDb(new Version(11, 4, 0))));

        await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `Parity80Animals`;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TABLE `Parity80Animals` (`Id` int NOT NULL AUTO_INCREMENT, `Type` varchar(64) NOT NULL, `Name` varchar(100) NOT NULL, `Breed` varchar(100) NULL, PRIMARY KEY (`Id`)) CHARACTER SET utf8mb4;");

        try
        {
            context.Animals.Add(
                new ParityDog
                {
                    Name = "Max",
                    Breed = "Poodle",
                });

            // Act
            await context.SaveChangesAsync();
            var dogs = await context
                .Animals
                .OfType<ParityDog>()
                .ToListAsync();

            // Assert
            Assert.Single(dogs);
        }
        finally
        {
            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS `Parity80Animals`;");
        }
    }

    private abstract class ParityAnimal
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
    }

    private sealed class ParityDog : ParityAnimal
    {
        public string Breed { get; init; } = "";
    }

    private sealed class TphParityContext : DbContext
    {
        public TphParityContext(
            DbContextOptions<TphParityContext> o
        ) : base(o) { }

        public DbSet<ParityAnimal> Animals => Set<ParityAnimal>();

        protected override void OnModelCreating(
            ModelBuilder m
        )
        {
            m.Entity<ParityAnimal>(e =>
            {
                e.ToTable("Parity80Animals");
                e
                    .HasDiscriminator<string>("Type")
                    .HasValue<ParityDog>("Dog");

                e
                    .Property("Type")
                    .HasMaxLength(64);

                e
                    .Property(a => a.Name)
                    .HasMaxLength(100);
            });

            m.Entity<ParityDog>(e => e
                .Property(d => d.Breed)
                .HasMaxLength(100));
        }
    }
}
