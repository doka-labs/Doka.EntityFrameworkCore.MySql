using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TimeSpanTypeMySqlTest : RelationalTypeTestBase<TimeSpan, TimeSpanTypeMySqlFixture>
{
    public TimeSpanTypeMySqlTest(
        TimeSpanTypeMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
