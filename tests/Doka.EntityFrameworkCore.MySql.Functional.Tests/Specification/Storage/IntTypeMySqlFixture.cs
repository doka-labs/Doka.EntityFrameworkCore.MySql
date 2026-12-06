using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class IntTypeMySqlFixture : RelationalTypeFixtureBase<int>
{
    public override int Value { get; } = int.MinValue;

    public override int OtherValue { get; } = int.MaxValue;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
