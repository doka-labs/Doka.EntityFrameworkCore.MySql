using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class ShortTypeMySqlFixture : RelationalTypeFixtureBase<short>
{
    public override short Value { get; } = short.MinValue;

    public override short OtherValue { get; } = short.MaxValue;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
