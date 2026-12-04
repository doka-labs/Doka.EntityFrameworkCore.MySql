namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

public sealed partial class TptManyToManyNoTrackingQueryMySqlTest
{
    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where(
        bool async
    ) => base.Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where(async);

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task
        Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where_EF_Property(
            bool async
        ) => base.Filtered_include_skip_navigation_order_by_skip_take_then_include_skip_navigation_where_EF_Property(
        async);
}
