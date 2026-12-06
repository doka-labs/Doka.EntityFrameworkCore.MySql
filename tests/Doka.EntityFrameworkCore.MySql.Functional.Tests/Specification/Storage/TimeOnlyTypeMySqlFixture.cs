using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class TimeOnlyTypeMySqlFixture : RelationalTypeFixtureBase<TimeOnly>
{
    public override TimeOnly Value { get; } = new(12, 30, 45);

    public override TimeOnly OtherValue { get; } = new(14, 0, 0);

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
