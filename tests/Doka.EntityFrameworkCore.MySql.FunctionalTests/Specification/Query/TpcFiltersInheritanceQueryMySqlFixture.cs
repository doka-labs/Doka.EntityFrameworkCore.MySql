namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Query;

public sealed class TpcFiltersInheritanceQueryMySqlFixture : TpcInheritanceQueryMySqlFixture
{
    public override bool EnableFilters => true;
}
