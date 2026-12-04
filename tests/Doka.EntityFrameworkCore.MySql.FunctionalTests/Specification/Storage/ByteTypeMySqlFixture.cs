using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.FunctionalTests.Specification.Storage;

public sealed class ByteTypeMySqlFixture : RelationalTypeFixtureBase<byte>
{
    public override byte Value { get; } = byte.MinValue;

    public override byte OtherValue { get; } = byte.MaxValue;

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
