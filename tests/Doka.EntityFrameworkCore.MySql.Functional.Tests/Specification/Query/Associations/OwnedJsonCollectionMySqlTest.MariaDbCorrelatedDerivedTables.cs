namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

public sealed partial class OwnedJsonCollectionMySqlTest
{
    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Distinct() => base.Distinct();

    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Distinct_projected(
        QueryTrackingBehavior queryTrackingBehavior
    ) => base.Distinct_projected(queryTrackingBehavior);

    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task GroupBy() => base.GroupBy();
}
