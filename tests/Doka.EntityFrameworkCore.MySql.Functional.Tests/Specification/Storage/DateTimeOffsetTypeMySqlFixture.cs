using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class DateTimeOffsetTypeMySqlFixture : RelationalTypeFixtureBase<DateTimeOffset>
{
    public override DateTimeOffset Value { get; } = new(
        2020,
        1,
        5,
        12,
        30,
        45,
        TimeSpan.FromHours(2));

    public override DateTimeOffset OtherValue { get; } = new(
        2020,
        1,
        5,
        12,
        30,
        45,
        TimeSpan.FromHours(3));

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
