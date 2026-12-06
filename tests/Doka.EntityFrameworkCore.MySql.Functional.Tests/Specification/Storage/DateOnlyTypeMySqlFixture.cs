using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class DateOnlyTypeMySqlFixture : RelationalTypeFixtureBase<DateOnly>
{
    public override DateOnly Value { get; } = new(2020, 1, 5);

    public override DateOnly OtherValue { get; } = new(2022, 5, 3);

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
