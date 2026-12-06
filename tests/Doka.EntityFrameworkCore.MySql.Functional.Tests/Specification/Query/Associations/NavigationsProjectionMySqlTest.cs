using Navigations = Microsoft.EntityFrameworkCore.Query.Associations.Navigations;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query.Associations;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class
    NavigationsProjectionMySqlTest : Navigations.NavigationsProjectionRelationalTestBase<NavigationsMySqlFixture>
{
    public NavigationsProjectionMySqlTest(
        NavigationsMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
