namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;
// These metadata-only overrides keep every unsupported official query explicit. The base
// implementation and its theory rows remain authoritative; only the MariaDB engine
// disposition changes at the provider boundary.

public sealed partial class ComplexJsonCollectionMySqlTest
{
    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Distinct() => base.Distinct();

    [Fact]
    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Distinct_over_projected_nested_collection()
        => base.Distinct_over_projected_nested_collection();
}
