
namespace LoadTestStudio.Engine.Execution;

public sealed class ConcurrentVirtualUserRunner
{
    private readonly VirtualUserExecutionService _executionService;

    public ConcurrentVirtualUserRunner(
        VirtualUserExecutionService executionService)
    {
        ArgumentNullException.ThrowIfNull(executionService);

        _executionService = executionService;
    }

    public async Task RunAsync(
        IReadOnlyList<VirtualUserExecutionRequest> requests,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);

        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = requests.ToArray();

        var identities = new HashSet<(Guid, int)>();

        foreach (var request in snapshot)
        {
            if (request is null)
            {
                throw new ArgumentException(
                    "Requests cannot contain null elements.",
                    nameof(requests));
            }

            var identity = (
                request.ThreadGroupId,
                request.VirtualUserId);

            if (!identities.Add(identity))
            {
                throw new ArgumentException(
                    "Duplicate virtual user identity detected.",
                    nameof(requests));
            }
        }

        using var linkedSource =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        var tasks = new Task[snapshot.Length];

        for (var index = 0;
             index < snapshot.Length;
             index++)
        {
            tasks[index] = ExecuteUserAsync(
                snapshot[index],
                linkedSource);
        }

        var completion = Task.WhenAll(tasks);

        try
        {
            await completion.ConfigureAwait(false);
        }
        catch
        {
            var failures = completion.Exception?
                .InnerExceptions;

            if (failures is { Count: > 1 })
            {
                throw new AggregateException(
                    "Multiple virtual users failed.",
                    failures);
            }

            throw;
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task ExecuteUserAsync(
        VirtualUserExecutionRequest request,
        CancellationTokenSource cancellationSource)
    {
        await Task.Yield();

        try
        {
            await _executionService.ExecuteAsync(
                request,
                cancellationSource.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
            when (cancellationSource.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception executionException)
        {
            Exception failure = executionException;

            if (executionException is OperationCanceledException)
            {
                failure = new InvalidOperationException(
                    "A virtual user cancelled unexpectedly.",
                    executionException);
            }

            try
            {
                cancellationSource.Cancel();
            }
            catch (Exception cancellationException)
            {
                throw new AggregateException(
                    "Execution and cancellation failed.",
                    failure,
                    cancellationException);
            }

            if (ReferenceEquals(failure, executionException))
            {
                throw;
            }

            throw failure;
        }
    }
}
