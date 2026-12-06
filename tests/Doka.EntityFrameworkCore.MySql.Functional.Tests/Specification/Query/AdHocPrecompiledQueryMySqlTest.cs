namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Query;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class AdHocPrecompiledQueryMySqlTest : AdHocPrecompiledQueryRelationalTestBase
{
    public AdHocPrecompiledQueryMySqlTest(
        NonSharedFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }

    protected override bool AlwaysPrintGeneratedSources => false;

    protected override PrecompiledQueryTestHelpers PrecompiledQueryTestHelpers
        => MySqlPrecompiledQueryTestHelpers.Instance;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
