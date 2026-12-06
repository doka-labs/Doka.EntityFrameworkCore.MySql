using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

[Trait("Category", "Spec")]
[Collection(FunctionalDatabaseTestGroup.Name)]
public sealed class DateOnlyTypeMySqlTest : RelationalTypeTestBase<DateOnly, DateOnlyTypeMySqlFixture>
{
    public DateOnlyTypeMySqlTest(
        DateOnlyTypeMySqlFixture fixture
    ) : base(fixture) { }
}
