namespace Doka.EntityFrameworkCore.MySql.Integration.Tests;

internal sealed class PausingBufferWriter : ExactBufferWriter, IDisposable
{
    private readonly TaskCompletionSource _readStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ManualResetEventSlim _release = new();

    public PausingBufferWriter(
        int capacity
    ) : base(capacity) { }

    public Task ReadStarted => _readStarted.Task;
    public void Dispose() => _release.Dispose();

    public override Memory<byte> GetMemory(
        int sizeHint = 0
    )
    {
        _readStarted.TrySetResult();

        return _release.Wait(TimeSpan.FromSeconds(15))
            ? base.GetMemory(sizeHint)
            : throw new TimeoutException("The cache read was not released by its concurrent writer.");
    }

    public void Release() => _release.Set();
}
