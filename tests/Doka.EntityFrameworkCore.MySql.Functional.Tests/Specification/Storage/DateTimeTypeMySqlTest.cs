using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class DateTimeTypeMySqlTest : RelationalTypeTestBase<DateTime, DateTimeTypeMySqlFixture>
{
    public DateTimeTypeMySqlTest(
        DateTimeTypeMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
