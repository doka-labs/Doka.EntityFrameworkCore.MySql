namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

public sealed partial class NavigationsSetOperationsMySqlTest
{
    [Theory]
    [SpecEngineLimitationTheory("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    [InheritedTheoryData]
    public override Task Over_assocate_collection_Select_nested_with_aggregates_projected(
        QueryTrackingBehavior queryTrackingBehavior
    ) => base.Over_assocate_collection_Select_nested_with_aggregates_projected(queryTrackingBehavior);

    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Over_associate_collections() => base.Over_associate_collections();

    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Over_different_collection_properties() => base.Over_different_collection_properties();

    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Over_nested_associate_collection() => base.Over_nested_associate_collection();
}
