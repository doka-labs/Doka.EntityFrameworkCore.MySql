using Microsoft.EntityFrameworkCore.TestModels.SpatialModel;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.CrossCutting.Spatial;

public sealed class MySqlSpatialFixture : SpatialFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    protected override IServiceCollection AddServices(
        IServiceCollection serviceCollection
    ) => base
        .AddServices(serviceCollection)
        .AddEntityFrameworkDokaMySqlNetTopologySuite();

    public override DbContextOptionsBuilder AddOptions(
        DbContextOptionsBuilder builder
    )
    {
        var optionsBuilder = base.AddOptions(builder);
        new MySqlDbContextOptionsBuilder(optionsBuilder).UseNetTopologySuite();

        return optionsBuilder;
    }

    protected override void OnModelCreating(
        ModelBuilder modelBuilder,
        DbContext context
    )
    {
        base.OnModelCreating(modelBuilder, context);

        modelBuilder
            .Entity<PointEntity>()
            .Property(entity => entity.PointZ)
            .HasColumnType("POINT");

        modelBuilder
            .Entity<PointEntity>()
            .Property(entity => entity.PointM)
            .HasColumnType("POINT");

        modelBuilder
            .Entity<PointEntity>()
            .Property(entity => entity.PointZM)
            .HasColumnType("POINT");
    }
}
