using Microsoft.EntityFrameworkCore.TestModels.SpatialModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Fixtures;

public sealed class SpatialQueryMySqlFixture : SpatialQueryRelationalFixture
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    protected override IServiceCollection AddServices(
        IServiceCollection serviceCollection
    ) => base
        .AddServices(serviceCollection)
        .AddEntityFrameworkDokaMySqlNetTopologySuite();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder,
        DbContext context
    )
    {
        base.OnModelCreating(modelBuilder, context);

        var typeMappingSource = context.GetService<IRelationalTypeMappingSource>();
        var pointMapping = typeMappingSource.FindMapping(typeof(Point))!;
        var geoPointMapping = (RelationalTypeMapping)pointMapping.WithComposedConverter(new GeoPointConverter());
        var functionBuilder = modelBuilder.HasDbFunction(
            typeof(GeoExtensions).GetMethod(nameof(GeoExtensions.Distance))!);

        functionBuilder.HasTranslation(arguments => new SqlFunctionExpression(
            "ST_Distance",
            arguments
                .Select(argument => argument.TypeMapping is null
                    ? ApplyTypeMapping(argument, geoPointMapping)
                    : argument)
                .ToArray(),
            nullable: true,
            argumentsPropagateNullability: arguments
                .Select(_ => true)
                .ToList(),
            typeof(double),
            typeMapping: null));

        functionBuilder.HasParameter("x")
            .Metadata.TypeMapping = geoPointMapping;

        functionBuilder.HasParameter("y")
            .Metadata.TypeMapping = geoPointMapping;
    }

    private static SqlExpression ApplyTypeMapping(
        SqlExpression expression,
        RelationalTypeMapping typeMapping
    ) => expression switch
    {
        ColumnExpression column => column.ApplyTypeMapping(typeMapping),
        SqlConstantExpression constant => constant.ApplyTypeMapping(typeMapping),
        SqlFunctionExpression function => function.ApplyTypeMapping(typeMapping),
        SqlParameterExpression parameter => parameter.ApplyTypeMapping(typeMapping),
        _ => expression,
    };
}
