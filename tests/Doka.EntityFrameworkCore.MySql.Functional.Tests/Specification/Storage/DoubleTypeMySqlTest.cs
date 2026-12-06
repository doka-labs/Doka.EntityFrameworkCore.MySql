using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class DoubleTypeMySqlTest : RelationalTypeTestBase<double, DoubleTypeMySqlFixture>
{
    public DoubleTypeMySqlTest(
        DoubleTypeMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
