
using LoadTestStudio.Core.Models;

namespace LoadTestStudio.Engine.Execution;

public sealed class ThreadGroupScheduler
{
    private readonly ConcurrentVirtualUserRunner _runner;

    public ThreadGroupScheduler(
        ConcurrentVirtualUserRunner runner)
    {
        ArgumentNullException.ThrowIfNull(runner);
        _runner = runner;
    }

    public Task RunAsync(
        ThreadGroup threadGroup,
        IReadOnlyList<TestElement> samplerElements,
        IReadOnlyDictionary<string, string>? globalVariables = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(threadGroup);
        ArgumentNullException.ThrowIfNull(samplerElements);

        if (threadGroup.Id == Guid.Empty)
            throw new ArgumentException(
                "Thread group ID cannot be empty.",
                nameof(threadGroup));

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            threadGroup.VirtualUsers);

        ArgumentOutOfRangeException.ThrowIfNegative(
            threadGroup.RampUpSeconds);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
            threadGroup.LoopCount);

        cancellationToken.ThrowIfCancellationRequested();

        var requests = new VirtualUserExecutionRequest[
            threadGroup.VirtualUsers];

        for (var index = 0; index < requests.Length; index++)
        {
            requests[index] = new VirtualUserExecutionRequest(
                threadGroup.Id,
                index + 1,
                threadGroup.LoopCount,
                samplerElements,
                globalVariables);
        }

        var rampUpDuration =
            TimeSpan.FromSeconds(threadGroup.RampUpSeconds);

        return _runner.RunAsync(
            requests,
            rampUpDuration,
            cancellationToken);
    }
}
