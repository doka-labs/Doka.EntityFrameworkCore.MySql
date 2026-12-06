using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class DateTimeTypeMySqlFixture : RelationalTypeFixtureBase<DateTime>
{
    public override DateTime Value { get; } = new(
        2020,
        1,
        5,
        12,
        30,
        45,
        DateTimeKind.Unspecified);

    public override DateTime OtherValue { get; } = new(
        2022,
        5,
        3,
        0,
        0,
        0,
        DateTimeKind.Unspecified);

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
