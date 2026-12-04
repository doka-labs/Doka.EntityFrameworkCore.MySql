namespace Doka.EntityFrameworkCore.MySql;

internal sealed class MySqlNetTopologySuiteOptionsExtension : IDbContextOptionsExtension
{
    public DbContextOptionsExtensionInfo Info => field ??= new MySqlNetTopologySuiteOptionsExtensionInfo(this);

    public void ApplyServices(
        IServiceCollection services
    )
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddEntityFrameworkDokaMySqlNetTopologySuite();
    }

    public void Validate(
        IDbContextOptions options
    ) => ArgumentNullException.ThrowIfNull(options);
}
