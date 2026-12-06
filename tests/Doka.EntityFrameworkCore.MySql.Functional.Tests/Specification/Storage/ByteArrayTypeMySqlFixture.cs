using Microsoft.EntityFrameworkCore.Types;

namespace Doka.EntityFrameworkCore.MySql.Functional.Tests.Specification.Storage;

public sealed class ByteArrayTypeMySqlFixture : RelationalTypeFixtureBase<byte[]>
{
    public override byte[] Value { get; } =
    [
        1,
        2,
        3,
    ];

    public override byte[] OtherValue { get; } =
    [
        4,
        5,
        6,
        7,
    ];

    public override Func<byte[], byte[], bool> Comparer { get; } = (left,
        right) => left.SequenceEqual(right);

    protected override ITestStoreFactory TestStoreFactory => MySqlTestStoreFactory.Instance;
}
