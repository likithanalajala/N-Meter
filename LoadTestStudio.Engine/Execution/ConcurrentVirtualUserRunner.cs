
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

    public Task RunAsync(
        IReadOnlyList<VirtualUserExecutionRequest> requests,
        CancellationToken cancellationToken = default)
    {
        return RunAsync(
            requests,
            TimeSpan.Zero,
            cancellationToken);
    }

    public async Task RunAsync(
        IReadOnlyList<VirtualUserExecutionRequest> requests,
        TimeSpan rampUpDuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentOutOfRangeException.ThrowIfLessThan(
            rampUpDuration, TimeSpan.Zero);

        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = requests.ToArray();
        var identities = new HashSet<(Guid, int)>();

        foreach (var request in snapshot)
        {
            if (request is null)
                throw new ArgumentException(
                    "Requests cannot contain null elements.",
                    nameof(requests));

            if (!identities.Add((
                request.ThreadGroupId,
                request.VirtualUserId)))
            {
                throw new ArgumentException(
                    "Duplicate virtual user identity detected.",
                    nameof(requests));
            }
        }

        using var linkedSource =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        var interval = snapshot.Length <= 1
            ? TimeSpan.Zero
            : TimeSpan.FromTicks(
                rampUpDuration.Ticks / snapshot.Length);

        var tasks = new Task[snapshot.Length];

        for (var index = 0; index < snapshot.Length; index++)
        {
            var startDelay = TimeSpan.FromTicks(
                interval.Ticks * index);

            tasks[index] = ExecuteUserAsync(
                snapshot[index],
                startDelay,
                linkedSource);
        }

        var completion = Task.WhenAll(tasks);

        try
        {
            await completion.ConfigureAwait(false);
        }
        catch
        {
            var failures = completion.Exception?.InnerExceptions;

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
        TimeSpan startDelay,
        CancellationTokenSource cancellationSource)
    {
        try
        {
            if (startDelay > TimeSpan.Zero)
            {
                await Task.Delay(
                    startDelay,
                    cancellationSource.Token).ConfigureAwait(false);
            }

            await _executionService.ExecuteAsync(
                request,
                cancellationSource.Token).ConfigureAwait(false);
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
                throw;

            throw failure;
        }
    }
}
