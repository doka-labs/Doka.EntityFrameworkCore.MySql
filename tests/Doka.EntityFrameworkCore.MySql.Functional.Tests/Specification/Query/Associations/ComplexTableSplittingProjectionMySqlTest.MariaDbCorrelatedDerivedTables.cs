namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

public sealed partial class ComplexTableSplittingProjectionMySqlTest
{
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Select_subquery_FirstOrDefault_complex_collection(
        QueryTrackingBehavior queryTrackingBehavior
    ) => base.Select_subquery_FirstOrDefault_complex_collection(queryTrackingBehavior);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Select_subquery_optional_related_FirstOrDefault(
        QueryTrackingBehavior queryTrackingBehavior
    ) => base.Select_subquery_optional_related_FirstOrDefault(queryTrackingBehavior);

    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Select_subquery_required_related_FirstOrDefault(
        QueryTrackingBehavior queryTrackingBehavior
    ) => base.Select_subquery_required_related_FirstOrDefault(queryTrackingBehavior);
}
