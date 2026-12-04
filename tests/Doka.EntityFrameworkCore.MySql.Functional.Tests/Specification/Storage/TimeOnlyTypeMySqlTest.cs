using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class TimeOnlyTypeMySqlTest : RelationalTypeTestBase<TimeOnly, TimeOnlyTypeMySqlFixture>
{
    public TimeOnlyTypeMySqlTest(
        TimeOnlyTypeMySqlFixture fixture,
        ITestOutputHelper testOutputHelper
    ) : base(fixture, testOutputHelper) { }
}
