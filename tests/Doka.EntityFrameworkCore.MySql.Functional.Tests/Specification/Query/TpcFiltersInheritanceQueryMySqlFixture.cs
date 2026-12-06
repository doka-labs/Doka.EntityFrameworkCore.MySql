namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class TpcFiltersInheritanceQueryMySqlFixture : TpcInheritanceQueryMySqlFixture
{
    public override bool EnableFilters => true;
}
