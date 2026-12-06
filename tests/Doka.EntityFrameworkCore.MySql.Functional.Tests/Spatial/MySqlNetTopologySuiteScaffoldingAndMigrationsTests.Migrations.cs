namespace Doka.EntityFrameworkCore.MySql.Functional.Tests;

public sealed partial class MySqlNetTopologySuiteScaffoldingAndMigrationsTests
{
    /// <summary>
    /// Verifies that the migrations pipeline emits the approved MySQL spatial SRID and SPATIAL INDEX SQL.
    /// </summary>
    [Fact]
    public void MySql_spatial_migrations_emit_srid_and_spatial_index_sql()
    {
        // Arrange
        using var sourceContext = new EmptySpatialContext(CreateOptions<EmptySpatialContext>(isMariaDb: false));
        using var targetContext =
            new SpatialMigrationsContext(CreateOptions<SpatialMigrationsContext>(isMariaDb: false));

        var differ = targetContext.GetService<IMigrationsModelDiffer>();
        var migrationsSqlGenerator = targetContext.GetService<IMigrationsSqlGenerator>();

        // Act
        var operations = differ.GetDifferences(
            sourceContext
                .GetService<IDesignTimeModel>()
                .Model
                .GetRelationalModel(),
            targetContext
                .GetService<IDesignTimeModel>()
                .Model
                .GetRelationalModel());

        var sql = string.Join(
            Environment.NewLine,
            migrationsSqlGenerator
                .Generate(operations, targetContext.Model)
                .Select(command => command.CommandText));

        // Assert
        Assert.Contains("`Location` point SRID 4326 NOT NULL", sql, StringComparison.Ordinal);
        Assert.Contains("CREATE SPATIAL INDEX", sql, StringComparison.Ordinal);
        Assert.Contains("(`Location`)", sql, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that MariaDB enforces the spatial SRID through its documented CHECK
    /// mechanism while preserving the spatial-index contract.
    /// </summary>
    [Fact]
    public void MariaDb_spatial_migrations_emit_srid_check_and_spatial_index_sql()
    {
        // Arrange
        using var sourceContext = new EmptySpatialContext(CreateOptions<EmptySpatialContext>(isMariaDb: true));
        using var targetContext =
            new SpatialMigrationsContext(CreateOptions<SpatialMigrationsContext>(isMariaDb: true));

        var differ = targetContext.GetService<IMigrationsModelDiffer>();
        var migrationsSqlGenerator = targetContext.GetService<IMigrationsSqlGenerator>();

        // Act
        var operations = differ.GetDifferences(
            sourceContext
                .GetService<IDesignTimeModel>()
                .Model
                .GetRelationalModel(),
            targetContext
                .GetService<IDesignTimeModel>()
                .Model
                .GetRelationalModel());

        var sql = string.Join(
            Environment.NewLine,
            migrationsSqlGenerator
                .Generate(operations, targetContext.Model)
                .Select(command => command.CommandText));

        // Assert
        Assert.Contains(
            "`Location` point NOT NULL CHECK (ST_SRID(`Location`) = 4326)",
            sql,
            StringComparison.Ordinal);

        Assert.DoesNotContain("SRID 4326", sql, StringComparison.Ordinal);
        Assert.Contains("CREATE SPATIAL INDEX", sql, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that invalid multi-column spatial indexes fail validation with the approved diagnostic.
    /// </summary>
    [Fact]
    public void Invalid_multi_column_spatial_indexes_fail_validation_explicitly()
    {
        // Arrange
        var sink = new TestLogSink();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(new TestLoggerProvider(sink)));
        using var context =
            new InvalidSpatialIndexContext(CreateOptions<InvalidSpatialIndexContext>(false, loggerFactory));

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => _ = context.Model);
        var entry = Assert.Single(
            sink.Entries,
            logEntry => logEntry.EventId == MySqlEventId.InvalidSpatialIndexConfiguration
                && logEntry.Category == DbLoggerCategory.Model.Validation.Name);

        // Assert
        Assert.Contains("exactly one property", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(LogLevel.Error, entry.LogLevel);
        Assert.Equal(DbLoggerCategory.Model.Validation.Name, entry.Category);
    }

    [UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
    private sealed class SpatialMigrationsContext : DbContext
    {
        public SpatialMigrationsContext(
            DbContextOptions options
        ) : base(options) { }

        public DbSet<SpatialEntity> SpatialEntities => Set<SpatialEntity>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<SpatialEntity>(entity =>
            {
                entity
                    .Property(item => item.Location)
                    .HasSrid(4326);

                entity
                    .HasIndex(item => item.Location)
                    .IsSpatial();
            });
        }
    }

    private sealed class InvalidSpatialIndexContext : DbContext
    {
        public InvalidSpatialIndexContext(
            DbContextOptions options
        ) : base(options) { }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder
        )
        {
            modelBuilder.Entity<InvalidSpatialIndexEntity>(entity =>
            {
                entity
                    .HasIndex(item => new
                    {
                        item.Location,
                        item.AlternateLocation,
                    })
                    .IsSpatial();
            });
        }
    }

    private sealed class SpatialEntity
    {
        public int Id { get; init; }

        public Point Location { get; init; } = null!;
    }

    private sealed class InvalidSpatialIndexEntity
    {
        public int Id { get; init; }

        public Point Location { get; init; } = null!;

        public Point AlternateLocation { get; init; } = null!;
    }
}
