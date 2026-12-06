using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class ByteTypeMySqlFixture : RelationalTypeFixtureBase<byte>
{
    public override byte Value { get; } = byte.MinValue;

    public override byte OtherValue { get; } = byte.MaxValue;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
