using NetTopologySuite.Geometries.Utilities;
using NetTopologySuite.Operation.Union;

namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

public sealed partial class MySqlNetTopologySuiteContractIntegrationTests
{
    /// <summary>Retains migration, enforcement, catalog recovery, and scaffolding as one SRID lifecycle.</summary>
    [RequiresDatabaseTargetsTheory(
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123)]
    [MemberData(nameof(MariaDbCases))]
    public async Task MariaDb_srid_check_migrates_enforces_and_scaffolds(
        string target
    )
    {
        // Arrange
        var engine = Enum.Parse<IntegrationDatabaseTarget>(target);
        var connectionString = GetConnectionString(engine, "Srid");
        await DropContractTablesAsync(connectionString, CancellationToken.None)
            .ConfigureAwait(false);

        await using var source = new EmptySpatialContractContext(
            CreateOptions<EmptySpatialContractContext>(connectionString, engine));

        await using var context = new SpatialSridContractContext(
            CreateOptions<SpatialSridContractContext>(connectionString, engine));

        await using var provider = ScaffoldingTestServices.CreateDesignTimeServiceProvider(
            includeSpatialServices: true);

        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var databaseOptions = new DatabaseModelFactoryOptions([SridTable], Array.Empty<string>());

        try
        {
            // WHY: Each observation depends on the same schema transition:
            // generated DDL must be enforced and then recovered as SRID metadata.
            // Act
            var operations = context
                .GetService<IMigrationsModelDiffer>()
                .GetDifferences(
                    source
                        .GetService<IDesignTimeModel>()
                        .Model
                        .GetRelationalModel(),
                    context
                        .GetService<IDesignTimeModel>()
                        .Model
                        .GetRelationalModel());

            var commands = context
                .GetService<IMigrationsSqlGenerator>()
                .Generate(operations, context.Model);

            var sql = string.Join(Environment.NewLine, commands.Select(command => command.CommandText));

            foreach (var command in commands)
            {
                await context
                    .Database
                    .ExecuteSqlRawAsync(command.CommandText)
                    .ConfigureAwait(false);
            }

            var showCreate = await ReadShowCreateTableAsync(connectionString, SridTable, CancellationToken.None)
                .ConfigureAwait(false);

            var failure = await Record.ExceptionAsync(() => context.Database.ExecuteSqlRawAsync(
                $"INSERT INTO `{SridTable}` (`Id`, `Location`) VALUES (1, ST_GeomFromText('POINT (1 2)', 0));"));

            var databaseModel = services
                .GetRequiredService<IDatabaseModelFactory>()
                .Create(connectionString, databaseOptions);

            var scaffolded = services
                .GetRequiredService<IReverseEngineerScaffolder>()
                .ScaffoldModel(
                    connectionString,
                    databaseOptions,
                    new ModelReverseEngineerOptions(),
                    ScaffoldingTestServices.CreateCodeGenerationOptions(connectionString));

            // Assert
            Assert.Contains("CHECK (ST_SRID(`Location`) = 4326)", sql, StringComparison.Ordinal);
            Assert.DoesNotContain("point SRID 4326", sql, StringComparison.OrdinalIgnoreCase);
            Assert.True(showCreate.HasRow);
            var showCreateSql = showCreate.Sql;

            Assert.NotNull(showCreateSql);
            Assert.Contains("CHECK (srid(`Location`) = 4326)", showCreateSql, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(
                4025,
                Assert.IsType<MySqlException>(failure)
                    .Number);

            var table = Assert.Single(databaseModel.Tables);
            var location = Assert.Single(table.Columns, column => column.Name == "Location");

            Assert.Equal(
                4326,
                location.FindAnnotation(MySqlAnnotationNames.SpatialReferenceSystemId)
                    ?.Value);

            Assert.Null(table.FindAnnotation(MySqlAnnotationNames.ScaffoldingCheckConstraints));
            Assert.Contains(".HasSrid(4326)", scaffolded.ContextFile.Code, StringComparison.Ordinal);
            Assert.DoesNotContain("HasCheckConstraint", scaffolded.ContextFile.Code, StringComparison.Ordinal);
        }
        finally
        {
            await DropContractTablesAsync(connectionString, CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    /// <summary>Verifies one buffer or aggregate operation with the engine's supported overload.</summary>
    [RequiresDatabaseTargetsTheory(
        IntegrationDatabaseTarget.MySql84,
        IntegrationDatabaseTarget.MySql97,
        IntegrationDatabaseTarget.MariaDb123)]
    [MemberData(nameof(GeometryFunctionCases))]
    public async Task Supported_geometry_function_executes(
        string target,
        string function
    )
    {
        // Arrange
        var engine = Enum.Parse<IntegrationDatabaseTarget>(target);
        await using var context = await _fixture.CreateFunctionContextAsync(engine, CancellationToken.None);
        var query = function switch
        {
            "Buffer" when engine == IntegrationDatabaseTarget.MariaDb123 =>
                context.Rows.Select(row => row.LeftGeometry!.Buffer(1)),
            "Buffer" => context.Rows.Select(row => row.LeftGeometry!.Buffer(1, 4)),
            "Combine" => context
                .Rows
                .GroupBy(_ => 1)
                .Select(group => GeometryCombiner.Combine(
                    group.Select(row => row.LeftGeometry))),
            "Union" => context
                .Rows
                .GroupBy(_ => 1)
                .Select(group => UnaryUnionOp.Union(
                    group.Select(row => row.LeftGeometry))),
            "Envelope" => context
                .Rows
                .GroupBy(_ => 1)
                .Select(group => EnvelopeCombiner.CombineAsGeometry(
                    group.Select(row => row.LeftGeometry))),
            _ => throw new ArgumentOutOfRangeException(nameof(function)),
        };

        // Act
        var actual = await query
            .SingleAsync()
            .ConfigureAwait(false);

        // Assert
        Assert.False(actual.IsEmpty);
    }

    /// <summary>Verifies one nullable projection over the complete dimension/order matrix.</summary>
    [RequiresDatabaseTargetsTheory(
        IntegrationDatabaseTarget.MariaDb1011,
        IntegrationDatabaseTarget.MariaDb114,
        IntegrationDatabaseTarget.MariaDb118,
        IntegrationDatabaseTarget.MariaDb123)]
    [MemberData(nameof(MariaDbCases))]
    public async Task MariaDb_crosses_matches_nts_for_every_dimension_order(
        string target
    )
    {
        // Arrange
        await using var context = await _fixture.CreateCrossesContextAsync(
            Enum.Parse<IntegrationDatabaseTarget>(target),
            CancellationToken.None);

        var cases = CreateCrossesCases();
        var expected = cases
            .Select(pair => (bool?)pair.Left.Crosses(pair.Right))
            .Concat([null, null, null])
            .ToArray();

        var query = context
            .Rows
            .OrderBy(row => row.Id)
            .Select(row => (bool?)row.LeftGeometry!.Crosses(row.RightGeometry!));

        // WHY: One server projection dispatches over all dimension orders and
        // both nullable operands; the complete result vector is the contract.
        // Act
        var actual = await query
            .ToListAsync()
            .ConfigureAwait(false);

        // Assert
        Assert.Contains(true, expected);
        Assert.Contains(false, expected);
        Assert.Equal(3, expected.Count(result => result is null));
        Assert.Equal(expected, actual);
    }
}
