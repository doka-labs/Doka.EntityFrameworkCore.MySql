using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class LongTypeMySqlFixture : RelationalTypeFixtureBase<long>
{
    public override long Value { get; } = long.MinValue;

    public override long OtherValue { get; } = long.MaxValue;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
