namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed partial class PrecompiledQueryMySqlTest : PrecompiledQueryRelationalTestBase,
    IClassFixture<PrecompiledQueryMySqlFixture>
{
    public PrecompiledQueryMySqlTest(
        PrecompiledQueryMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }

    protected override bool AlwaysPrintGeneratedSources => false;
}
