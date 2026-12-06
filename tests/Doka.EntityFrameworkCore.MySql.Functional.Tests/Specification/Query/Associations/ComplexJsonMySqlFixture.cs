using ComplexJson = Microsoft.EntityFrameworkCore.Query.Associations.ComplexJson;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

/// <summary>
/// Shares one seeded JSON association model across the six official query perspectives.
/// </summary>
public sealed class ComplexJsonMySqlFixture : ComplexJson.ComplexJsonRelationalFixtureBase
{
    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
