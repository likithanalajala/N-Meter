
using LoadTestStudio.Core.Execution;
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Engine.Results;

namespace LoadTestStudio.Engine.Execution;

public sealed class VirtualUserExecutor
{
    private readonly VirtualUserRunner _runner;
    private readonly SampleResultPublisher _publisher;

    public VirtualUserExecutor(
        VirtualUserRunner runner,
        SampleResultPublisher publisher)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(publisher);

        _runner = runner;
        _publisher = publisher;
    }

    public async Task ExecuteAsync(
        VirtualUserContext context,
        IReadOnlyList<ISampler> samplers,
        int loopCount,
        CancellationToken cancellationToken = default)
    {
        await foreach (var result in _runner.RunAsync(
            context,
            samplers,
            loopCount,
            cancellationToken).ConfigureAwait(false))
        {
            await _publisher.PublishAsync(
                result,
                cancellationToken).ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }
}
