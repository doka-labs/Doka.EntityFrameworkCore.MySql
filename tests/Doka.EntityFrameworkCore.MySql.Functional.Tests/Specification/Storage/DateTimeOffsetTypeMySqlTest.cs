using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class DateTimeOffsetTypeMySqlTest : RelationalTypeTestBase<DateTimeOffset, DateTimeOffsetTypeMySqlFixture>
{
    public DateTimeOffsetTypeMySqlTest(
        DateTimeOffsetTypeMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
