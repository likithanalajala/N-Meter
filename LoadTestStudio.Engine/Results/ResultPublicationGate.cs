
namespace LoadTestStudio.Engine.Results;

public sealed class ResultPublicationGate : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    internal Task EnterAsync(
        CancellationToken cancellationToken)
    {
        return _semaphore.WaitAsync(cancellationToken);
    }

    internal void Exit()
    {
        _semaphore.Release();
    }

    public void Dispose()
    {
        _semaphore.Dispose();
    }
}
