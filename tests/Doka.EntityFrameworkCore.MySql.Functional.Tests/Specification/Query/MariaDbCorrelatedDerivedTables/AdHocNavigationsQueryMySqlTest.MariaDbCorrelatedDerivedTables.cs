namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;
// These metadata-only overrides keep every unsupported official query explicit. The base
// implementation and its theory rows remain authoritative; only the MariaDB engine
// disposition changes at the provider boundary.

public sealed partial class AdHocNavigationsQueryMySqlTest
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;

    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Let_multiple_references_with_reference_to_outer()
        => base.Let_multiple_references_with_reference_to_outer();

    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task Projection_with_multiple_includes_and_subquery_with_set_operation()
        => base.Projection_with_multiple_includes_and_subquery_with_set_operation();

    [SpecEngineLimitationFact("MDB-CORRELATED-DERIVED-TABLE", "mariadb114", "mariadb118")]
    public override Task SelectMany_and_collection_in_projection_in_FirstOrDefault()
        => base.SelectMany_and_collection_in_projection_in_FirstOrDefault();
}
