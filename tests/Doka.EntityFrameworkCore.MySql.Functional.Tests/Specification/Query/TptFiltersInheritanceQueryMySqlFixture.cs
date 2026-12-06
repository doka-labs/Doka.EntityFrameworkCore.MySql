namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed class TptFiltersInheritanceQueryMySqlFixture : TptInheritanceQueryMySqlFixture
{
    public override bool EnableFilters => true;
}
