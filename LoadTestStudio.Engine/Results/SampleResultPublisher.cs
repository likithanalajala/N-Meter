
using LoadTestStudio.Core.Interfaces;
using LoadTestStudio.Core.Results;

namespace LoadTestStudio.Engine.Results;

public sealed class SampleResultPublisher
{
    private readonly IResultListener[] _listeners;
    private readonly ResultPublicationGate? _gate;

    public SampleResultPublisher(
        IEnumerable<IResultListener> listeners,
        ResultPublicationGate? gate = null)
    {
        ArgumentNullException.ThrowIfNull(listeners);

        _listeners = listeners.ToArray();
        _gate = gate;

        if (_listeners.Any(listener => listener is null))
        {
            throw new ArgumentException(
                "Listeners cannot contain null elements.",
                nameof(listeners));
        }
    }

    public async Task PublishAsync(
        SampleResult result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);

        cancellationToken.ThrowIfCancellationRequested();

        if (_gate is null)
        {
            await PublishCoreAsync(
                result,
                cancellationToken).ConfigureAwait(false);

            return;
        }

        await _gate.EnterAsync(
            cancellationToken).ConfigureAwait(false);

        try
        {
            await PublishCoreAsync(
                result,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Exit();
        }
    }

    private async Task PublishCoreAsync(
        SampleResult result,
        CancellationToken cancellationToken)
    {
        foreach (var listener in _listeners)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await listener.OnSampleCompletedAsync(
                result,
                cancellationToken).ConfigureAwait(false);
        }
    }
}
