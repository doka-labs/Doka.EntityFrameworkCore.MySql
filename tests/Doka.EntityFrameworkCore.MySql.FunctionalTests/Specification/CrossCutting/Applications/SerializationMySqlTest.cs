using Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.CrossCutting.Fixtures;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.CrossCutting.Applications;

/// <summary>
/// Verifies serialization behavior without provider-specific model divergence.
/// </summary>
[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class SerializationMySqlTest : SerializationTestBase<MySqlF1Fixture>
{
    public SerializationMySqlTest(
        MySqlF1Fixture fixture
    ) : base(fixture) { }
}
