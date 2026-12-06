namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class CacheSequenceSegment : ReadOnlySequenceSegment<byte>
{
    public CacheSequenceSegment(
        ReadOnlyMemory<byte> memory
    )
    {
        Memory = memory;
    }

    public CacheSequenceSegment Append(
        ReadOnlyMemory<byte> memory
    )
    {
        var segment = new CacheSequenceSegment(memory) { RunningIndex = RunningIndex + Memory.Length };
        Next = segment;

        return segment;
    }
}
