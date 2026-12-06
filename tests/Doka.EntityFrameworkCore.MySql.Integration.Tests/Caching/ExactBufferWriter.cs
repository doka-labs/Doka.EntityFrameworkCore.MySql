namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal class ExactBufferWriter : IBufferWriter<byte>
{
    private readonly byte[] _buffer;

    public ExactBufferWriter(
        int capacity
    )
    {
        _buffer = new byte[capacity];
    }

    public int WrittenCount { get; private set; }
    public int BufferRequests { get; private set; }

    public byte[] WrittenBytes => _buffer
        .AsSpan(0, WrittenCount)
        .ToArray();

    public void Advance(
        int count
    )
    {
        Assert.InRange(count, 0, _buffer.Length - WrittenCount);
        WrittenCount += count;
    }

    public virtual Memory<byte> GetMemory(
        int sizeHint = 0
    )
    {
        BufferRequests++;
        Assert.InRange(sizeHint, 1, _buffer.Length - WrittenCount);

        return _buffer.AsMemory(WrittenCount);
    }

    public Span<byte> GetSpan(
        int sizeHint = 0
    ) => GetMemory(sizeHint)
        .Span;
}
