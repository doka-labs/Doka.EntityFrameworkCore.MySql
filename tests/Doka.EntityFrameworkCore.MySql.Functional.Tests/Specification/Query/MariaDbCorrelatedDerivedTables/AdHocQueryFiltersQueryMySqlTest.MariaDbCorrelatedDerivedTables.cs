namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed partial class AdHocQueryFiltersQueryMySqlTest
{
    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Group_by_multiple_aggregate_joining_different_tables(
        bool async
    ) => base.Group_by_multiple_aggregate_joining_different_tables(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Group_by_multiple_aggregate_joining_different_tables_with_query_filter(
        bool async
    ) => base.Group_by_multiple_aggregate_joining_different_tables_with_query_filter(async);
}
